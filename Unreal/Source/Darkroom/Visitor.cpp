#include "Salon.h"
#include "Camera/CameraComponent.h"
#include "Components/AudioComponent.h"
#include "Components/PrimitiveComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Sound/SoundWave.h"

namespace
{
    constexpr int Puppet[]={11,14,15,16,17,18,24,25,26};
    constexpr float RoomGain=2.5f; // +8 dB on game sounds only, before spatial attenuation.

    float Smooth(float T)
    {
        T=FMath::Clamp(T,0.f,1.f);
        return T*T*(3-2*T);
    }
}

void ASalonPawn::StartAmbience()
{
    PreviousPosition=GetActorLocation();
    const bool Test=FParse::Param(FCommandLine::Get(),TEXT("SalonRehearsal"));
    ArmedAt=Test?0:FMath::FRandRange(.6f,2.4f);
    NoticeDelay=Test?.14f:FMath::FRandRange(.12f,.29f);
    CrossingDelay=Test?.26f:FMath::FRandRange(.24f,1.14f);
    ExitAt=Test?345:FMath::FRandRange(320.f,470.f);
    for (const TCHAR* Name : {TEXT("Rain"),TEXT("Hum"),TEXT("Steps"),TEXT("Foley"),TEXT("Click"),TEXT("Motor"),TEXT("ClockTickWood"),TEXT("ClockTock")})
    {
        const FString Path=FString::Printf(TEXT("/Game/Surfaces/%s.%s"),Name,Name);
        if (auto* Wave=LoadObject<USoundWave>(nullptr,*Path)) Sounds.Add(FName(Name),Wave);
        else UE_LOG(LogTemp,Error,TEXT("Missing room audio %s"),Name);
    }
    auto Loop=[this](FName Name,FVector Source,float Radius)
    {
        auto* Track=NewObject<UAudioComponent>(this);
        Track->bAutoActivate=false;
        Track->bAllowSpatialization=true;
        Track->bOverrideAttenuation=true;
        auto& A=Track->AttenuationOverrides;
        A.bSpatialize=true;
        A.bAttenuate=true;
        A.StereoSpread=45;
        A.AttenuationShapeExtents=FVector(105,0,0);
        A.FalloffDistance=Radius;
        Track->SetWorldLocation(Source);
        Track->SetSound(Sounds.FindRef(Name));
        Track->RegisterComponent();
        Track->FadeIn(1.7f,1.f);
        return Track;
    };
    Rain=Loop("Rain",{-278,96,156},900);
    Hum=Loop("Hum",{44,-20,269},1050);
}

void ASalonPawn::PlayRoomSound(FName Name,FVector At,float Volume,float Pitch)
{
    if (!Sounds.Contains(Name)) return;
    auto* Voice=NewObject<UAudioComponent>(this);
    Voice->bAutoActivate=false;
    Voice->bAutoDestroy=true;
    Voice->bOverrideAttenuation=true;
    auto& Settings=Voice->AttenuationOverrides;
    Settings.bAttenuate=true;
    Settings.bSpatialize=true;
    Settings.AttenuationShapeExtents=FVector(85,0,0);
    Settings.FalloffDistance=720;
    Voice->SetWorldLocation(At);
    Voice->SetSound(Sounds[Name]);
    Voice->SetVolumeMultiplier(RoomGain*Volume);
    Voice->SetPitchMultiplier(Pitch);
    Voice->RegisterComponent();
    Voice->Play();
}

void ASalonPawn::Soundscape(float Dt)
{
    const FVector P=GetActorLocation();
    const float Distance=FVector::Dist2D(P,PreviousPosition);
    PreviousPosition=P;
    const bool Running=Distance>Dt*320;
    StepDistance+=Distance;
    if (StepDistance>=(Running?112:87))
    {
        StepDistance=0;
        ++Footfalls;
        PlayRoomSound("Steps",P+FRotator(0,Look.Yaw,0).RotateVector({0,Footfalls%2?14.:-14.,-155}),
                      Running?.81f:.57f,FMath::FRandRange(.91f,1.06f)*(Running?1.09f:1.f));
    }
    const float Target=.38f+.11f*(Distance>.01f)+.12f*(P.X>309)+.13f*(Phase>3)+.19f*(Visit!=EVisit::Quiet);
    Tension=FMath::FInterpTo(Tension,Target,Dt,.83f);
    const float ThroughDoor=P.X>315 && P.Y>0 ? .21f+.79f*Slide : 1.f;
    if (Hum) Hum->SetVolumeMultiplier(RoomGain*Tension*ThroughDoor);
    if (Rain)
    {
        const float Window=FMath::Clamp(float((335-P.X)/595),0.f,1.f);
        Rain->SetVolumeMultiplier(RoomGain*ThroughDoor*(.14f+.26f*Window));
    }
}

// Use the same walls as movement, including the actual moving edge of the slider.
bool ASalonPawn::VisiblePoint(FVector Point,float Angle) const
{
    const FVector P=GetActorLocation(),D=Point-P;
    const FVector Local=Look.UnrotateVector(D);
    const double HalfWidth=Local.X*FMath::Tan(FMath::DegreesToRadians(Eye->FieldOfView*.5f))*.95;
    if (Local.X<10 || FMath::Abs(Local.Y)>HalfWidth || FMath::Abs(Local.Z)>HalfWidth/1.78 ||
        (Look.Vector()|D.GetSafeNormal())<FMath::Cos(FMath::DegreesToRadians(Angle))) return false;
    for (const auto& Pair:Walls)
    {
        if ((Pair.Key==1 && Phase>=5) || (Pair.Key==2 && Phase!=5) || (Pair.Key==4 && Phase>=2)) continue;
        for (const FBox& Base:Pair.Value)
        {
            FBox Box=Base;
            if (Pair.Key==10) Box=Box.ShiftBy({0,160*Slide,0});
            if (FMath::LineBoxIntersection(Box,P,Point,D)) return false;
        }
    }
    return true;
}

void ASalonPawn::HideVisitor()
{
    for (int Id:Puppet) Show(Id,false);
    Visit=EVisit::Quiet;
    Rest=FMath::FRandRange(5.f,9.f);
    Pace=Gaze=Dwell=0;
}

// Exported limbs are in centimetres relative to the feet, facing -X.
// Compose hip, shoulder and neck transforms before moving to world space.
void ASalonPawn::StageVisitor(FVector At,float Yaw,float Tilt,float Stride,float Glance)
{
    const FVector Hip(0,0,125);
    const FQuat Turn=FRotator(0,Yaw,0).Quaternion();
    const FQuat Body=Turn*FRotator(0,0,Tilt*1.32f).Quaternion();
    for (int Id:Puppet)
    {
        const int Side=(Id==15 || Id==17)?-1:1;
        FVector Joint=Hip;
        FRotator Rotation=FRotator::ZeroRotator;
        if (Id==14 || Id>=24) { Joint={-18,0,229}; Rotation={0,Glance,-Tilt*.27f}; }
        if (Id==15 || Id==16) { Joint={-3,Side*35.,202}; Rotation={Side*Stride*13,0,0}; }
        if (Id==17 || Id==18) { Joint={0,Side*17.,125}; Rotation={-Side*Stride*15,0,0}; }
        const FQuat Parent=(Id==17 || Id==18)?Turn:Body;
        const FQuat Q=Parent*Rotation.Quaternion();
        const FVector Centre=At+Turn.RotateVector(Hip)+Parent.RotateVector(Joint-Hip);
        FTransform T(Q,Centre-Q.RotateVector(Joint));
        if (Id>=24)
        {
            // Rigid hinges in head space, composed before the neck transform.
            const auto Pulse=[](double PhaseTime,double Middle,double Width)
            {
                return FMath::Exp(-FMath::Square((PhaseTime-Middle)/Width));
            };
            const double Time=FMath::Fmod(double(Pace),2.6);
            const double Twitch=Pulse(Time,.27,.06)-.55*Pulse(Time,.37,.05)+.76*Pulse(Time,.48,.07)+.6*Pulse(Time,1.81,.09);
            const double Squint=Pulse(Time,Id==26?.92:.78,.25);
            const FVector Pivot=Id==24?FVector(-23.0416,-1.4083,238.6008):
                Id==25?FVector(-35.6104,-7.49475,251.008):FVector(-35.804,7.1774,249.9728);
            const double Angle=Id==24?7.5*Twitch:(Id==25?32.:6.)*Squint;
            const FQuat Hinge(FVector(0,-.9945219,.1045285),FMath::DegreesToRadians(Angle));
            T=FTransform(Hinge,Pivot-Hinge.RotateVector(Pivot))*T;
        }
        if (!Groups.Contains(Id)) continue;
        for (auto* Part:Groups.FindChecked(Id))
        {
            Part->SetWorldTransform(T);
            Part->SetVisibility(true);
        }
        if (Id==14) VisitorPosition=T.TransformPosition(FVector(-34,0,249));
    }
}

// Darkroom.Visitor.cs: appearances are world-space and never capture player controls.
void ASalonPawn::AdvanceVisitor(float Dt)
{
    if (Cabinet>=0 || Phase==7) return;
    const FVector P=GetActorLocation();
    Rest-=Dt;
    ArmedAt-=Dt;
    if (Phase==6)
    {
        if (!Departed && Visit==EVisit::Quiet && P.Y<0 && P.X>ExitAt)
        {
            Visit=EVisit::Leaving;
            Pace=0;
        }
        if (Visit==EVisit::Leaving)
        {
            Pace+=Dt;
            const float T=FMath::Min(Pace/1.26f,1.f),A=Smooth(T);
            StageVisitor({806+22*A,-200+157*A,0},-88*FMath::Min(3*T,1.f),0,.63f*FMath::Sin(T*10),48*A);
            if (T>=1) { Departed=true; HideVisitor(); }
        }
        if (Departed && P.Y<0 && P.X>636) Phase=7;
        return;
    }
    if (!Watched && (Phase==1 || Phase==2) && P.X<70 && ArmedAt<=0 && Slide>0 &&
        !VisiblePoint({291,110,158},65))
    {
        Watched=true;
        Visit=EVisit::Watching;
        Gaze=Pace=Lean=0;
    }
    if (Visit==EVisit::Watching || Visit==EVisit::Retreating)
    {
        Pace+=Dt;
        if (Visit==EVisit::Watching)
        {
            Lean=Smooth(Pace/.78f);
            Gaze=VisiblePoint(VisitorPosition,23)?Gaze+Dt:0;
            if (Gaze>NoticeDelay || Pace>12 || P.X>145 || Phase>2 || Slide==0)
            {
                Visit=EVisit::Retreating;
                Pace=0;
            }
        }
        const float Back=Visit==EVisit::Retreating?Smooth(Pace/.41f):0;
        const float A=Lean*(1-Back);
        StageVisitor({356+18*Back,39+9*A,0},12,33*A,0,3);
        if (Back>=1) HideVisitor();
        return;
    }
    if (Phase!=4) return;
    if (!Crossed && Rest<=0 && P.X>332)
    {
        Dwell+=Dt;
        if (Dwell>CrossingDelay && Slide>.6f && VisiblePoint({295,149,148},51))
        {
            Visit=EVisit::Crossing;
            Crossed=true;
            Reversed=P.Y<146;
            Pace=0;
        }
    }
    if (Visit==EVisit::Crossing)
    {
        const float Before=Pace;
        Pace+=Dt;
        const float T=FMath::Min(Pace/.94f,1.f),Beat=4*PI*T;
        const float Route=Reversed?1-T:T;
        FVector At=FMath::Lerp(FVector(144,289,0),FVector(248,-58,0),Route);
        At.X-=49*FMath::Sin(T*PI);
        At.Z=-6.8*FMath::Square(FMath::Sin(Beat));
        const float Turn=Reversed?-90:90;
        StageVisitor(At,Turn-17+24*FMath::Cos(PI*T),0,FMath::Sin(Beat),T>=1?-Turn*.62f:0);
        if (Before<.94f && int(Before/.235f)!=int(Pace/.235f))
            PlayRoomSound("Steps",At,.54f,FMath::FRandRange(.82f,.91f));
        if (T>=1 && !VisiblePoint(VisitorPosition,76) && !VisiblePoint(At+FVector(0,0,100),76))
            HideVisitor();
    }
}

