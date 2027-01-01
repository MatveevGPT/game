#include "Misc/ConfigCacheIni.h"
#include "Salon.h"
#if WITH_EDITOR
#include "AudioMixerBlueprintLibrary.h"
#endif
#include "Camera/CameraComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/SpotLightComponent.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Engine/Canvas.h"
#include "Engine/TextureRenderTarget2D.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "UnrealClient.h"
#include "Materials/MaterialInstanceDynamic.h"

namespace
{
    bool ActiveWall(int Id, int Phase, bool Sealed)
    {
        if (Id==10) return Sealed;
        if (Id==1) return Phase<5;
        if (Id==2) return Phase==5;
        if (Id==4) return Phase<2;
        return true;
    }
}

void ASalonPawn::SetLabPower(bool Power)
{
    Powered=Power;
    UpdateSymbols();
    LabFill->SetVisibility(Power);
    Lab->SetVisibility(Power);
    if (StripMaterial)
    {
        StripMaterial->SetVectorParameterValue("Tint",FLinearColor(1,.03,.01)*(Power?1.f:.12f));
        StripMaterial->SetScalarParameterValue("Glow",Power?2.2f:0.f);
    }
}

bool ASalonPawn::Near() const
{
    if (!Ready || Busy() || !Targets.IsValidIndex(Phase)) return false;
    const FVector P=GetActorLocation(), T=Targets[Phase], D=T-P;
    if (Phase==2 || Phase==3) return false;
    if (Phase==4 && P.X>280) return false;
    if (D.Size()>232 || FVector::DotProduct(D.GetSafeNormal(),Look.Vector())<.69) return false;
    for (const auto& Pair : Walls)
    {
        if (!ActiveWall(Pair.Key,Phase,Slide<1)) continue;
        for (const FBox& Box : Pair.Value)
            if (!Box.ExpandBy(1).IsInside(T) && FMath::LineBoxIntersection(Box,P,T,D)) return false;
    }
    return true;
}

void ASalonPawn::Move(FVector Delta)
{
    const int Steps=FMath::Max(1,FMath::CeilToInt(Delta.Size()/5.0));
    FVector P=GetActorLocation();
    for (int Step=0; Step<Steps; ++Step)
    for (int Axis=0; Axis<2; ++Axis)
    {
        FVector Q=P;
        Q[Axis]+=Delta[Axis]/Steps;
        bool Blocked=false;
        for (const auto& Pair : Walls)
        {
            if (!ActiveWall(Pair.Key,Phase,Slide<1)) continue;
            for (const FBox& Box : Pair.Value)
                if (FVector::DistSquared2D(Q,Box.GetClosestPointTo(Q))<24*24) { Blocked=true; break; }
            if (Blocked) break;
        }
        if (!Blocked) P=Q;
    }
    SetActorLocation(P);
}

void ASalonPawn::Tick(float Dt)
{
    Super::Tick(Dt);
    auto* PC=Cast<APlayerController>(GetController());
    if (!Ready || !PC) return;
#if WITH_EDITOR
    // Explicit standalone review only. No encounters, cursor input or scene edits.
    if (FParse::Param(FCommandLine::Get(),TEXT("SalonProof")) || FParse::Param(FCommandLine::Get(),TEXT("ArcadeProof")))
    {
        struct FView { const TCHAR* Name; FVector From, To; };
        static const FView Views[]={
            {TEXT("Hall"),{-236,-186,161},{264,-14,142}},
            {TEXT("Open"),{-174,0,160},{-275,0,160}},
            {TEXT("Closed"),{-174,0,160},{-275,0,160}},
            {TEXT("Counter"),{-129,-165,78},{-34,-165,49}},
            {TEXT("Lab"),{145,148,174},{280,148,244}},
            {TEXT("Numbers"),{162,-220,129},{232,-220,129}},
            {TEXT("Gallery"),{0,227,177},{0,384,187}},
            {TEXT("Archive"),{89,-242,161},{65,-382,178}},
            {TEXT("Switch"),{436,45,144},{436,11,141}},
            {TEXT("Printer"),{487,216,155},{590,216,148}},
            {TEXT("Door"),{153,-200,162},{271,-200,165}},
            {TEXT("Tape"),{-49,-230,123},{-16,-241,102}},
            {TEXT("Plant"),{-83,-149,141},{-172,-289,120}},
            {TEXT("Street"),{-223,168,149},{-930,33,157}},
            {TEXT("Shutter"),{116,146,153},{312,148,145}},
            {TEXT("Lamp"),{-43,-182,183},{45,-194,247}},
            {TEXT("Inside"),{432,161,159},{310,146,150}},
            {TEXT("Eject"),{492,215,164},{585,222,127}},
            {TEXT("Slider"),{122,136,156},{315,148,142}},
            {TEXT("Flip"),{-166,0,162},{-279,0,160}},
            {TEXT("Lift"),{-96,-63,162},{-6,-57,124}},
            {TEXT("Lever"),{436,45,144},{436,11,141}},
            {TEXT("Hinge"),{151,-200,162},{290,-200,144}},
            {TEXT("Clean"),{-236,-186,161},{264,-14,142}},
            {TEXT("Repeat"),{-236,-186,161},{264,-14,142}},
            {TEXT("Bindings"),{181,-276,76},{232,-276,76}},
            {TEXT("Posters"),{0,60,159},{0,386,176}},
            {TEXT("Pivot"),{-150,0,180},{-255,0,187}},
            {TEXT("Pan"),{-236,-186,161},{264,-14,142}},
            {TEXT("Return"),{-236,-186,161},{264,-14,142}},
            {TEXT("SafeLight"),{365,84,160},{571,194,149}},
            {TEXT("Clock"),{203,0,203},{281,0,203}},
            {TEXT("ClockLater"),{203,0,203},{281,0,203}},
            {TEXT("Rotor"),{-90,-20,155},{44,-20,268}},
            {TEXT("RotorLater"),{-90,-20,155},{44,-20,268}}
        };
        static int Index=0;
        static double Start=FPlatformTime::Seconds();
        if (FParse::Param(FCommandLine::Get(),TEXT("ArcadeProof")))
        {
            static const FView Rooms[]={
                {TEXT("ArcadeRoom"),{393,196,158},{618,200,129}},
                {TEXT("Code"),{-78,-80,150},{-14,-76,96}},
                {TEXT("EntranceGame"),{-114,161,148},{-152,293,129}},
                {TEXT("Cartridges"),{123,-198,142},{232,-204,125}},
                {TEXT("ArcadeSign"),{133,147,175},{300,147,215}},
                {TEXT("ArcadeLight"),{359,64,162},{616,178,149}},
                {TEXT("Fan"),{-90,-20,155},{44,-20,268}},
                {TEXT("ShelfOpen"),{91,-156,163},{230,-122,133}}
            };
            if (Index>=UE_ARRAY_COUNT(Rooms)) { FPlatformMisc::RequestExit(false); return; }
            if (Index==6) Pose(20,{44,-20,268.6},{0,29,0});
            if (Index==7) Animate(4,1);
            const FView& Shot=Rooms[Index];
            SetLabPower(Index==0 || Index==5);
            SetActorLocationAndRotation(Shot.From,(Shot.To-Shot.From).Rotation());
            if (FPlatformTime::Seconds()-Start>(Index==0?4.:1.) && !FScreenshotRequest::IsScreenshotRequested())
            {
                FScreenshotRequest::RequestScreenshot(FString(Shot.Name)+TEXT(".png"),false,false);
                Start=FPlatformTime::Seconds();
                ++Index;
            }
            return;
        }
        if (Index>=UE_ARRAY_COUNT(Views)) { FPlatformMisc::RequestExit(false); return; }
        const FView& View=Views[Index];
        Animate(0,Index==27?.425f:Index<2 || Index>=23?0.f:1.f);
        Animate(4,Index==10 || Index==22?1:0);
        Show(2,Index==10 || Index==22);
        Show(13,Index==10 || Index==22);
        SetLabPower(Index==9 || Index==17 || Index==21);
        if (Index==18) { Opening=true; Animate(6,.65f); }
        if (Index==19) Animate(0,.35f);
        if (Index==21) Animate(2,1);
        if (Index==22) Animate(5,.72f);
        Look=(View.To-View.From).Rotation();
        SetActorLocationAndRotation(View.From,Look);
        if (Index==20) Animate(1,.54f);
        if (Index==28 && FParse::Param(FCommandLine::Get(),TEXT("SalonEdges")))
        {
            // Trace the same small yaw sweep in each direction without tape noise.
            static int Sample=0;
            if (Sample<26)
            {
                const int N=Sample<13?Sample:25-Sample;
                Look.Yaw+=(N-6)*.045;
                SetActorRotation(Look);
                if (!FScreenshotRequest::IsScreenshotRequested())
                {
                    FScreenshotRequest::RequestScreenshot(FString::Printf(TEXT("Edge_%02d.png"),Sample),false,false);
                    ++Sample;
                }
                Start=FPlatformTime::Seconds();
                return;
            }
        }
        if (Index==28 || Index==29)
        {
            const double T=FMath::Clamp((FPlatformTime::Seconds()-Start)/1.07,0.,1.);
            Look.Yaw+=12*FMath::Sin(PI*T)*(Index==28?1:-1);
            SetActorRotation(Look);
        }
        if (Index>=23 && Index!=30 && TapeOn)
        {
            Eye->AddOrUpdateBlendable(Tape,0);
            TapeOn=false;
            Opening=false;
            Pose(10,FVector::ZeroVector,FRotator::ZeroRotator,{0,56,0});
            Animate(1,0);
            Animate(2,0);
        }
        if (Index==30) { Eye->AddOrUpdateBlendable(Tape,1); Animate(6,1); Animate(2,1); }
        if (Index>=31)
        {
            const FVector Pivot(281,0,202.645);
            Pose(23,Pivot,{0,0,Index==32?90.:0.});
            Pose(20,{44,-20,268.6},{0,Index==34?36.:0.,0});
        }
        if (FPlatformTime::Seconds()-Start>(Index==0?8.:1.2) && !FScreenshotRequest::IsScreenshotRequested())
        {
            FScreenshotRequest::RequestScreenshot(FString(TEXT("Proof_"))+View.Name+TEXT(".png"),false,false);
            Start=FPlatformTime::Seconds();
            ++Index;
        }
        return;
    }
#endif
    const int PreviousSecond=FMath::FloorToInt(ClockTime);
    ClockTime+=Dt;
    const int Second=FMath::FloorToInt(ClockTime);
    RotorAngle=FMath::Fmod(RotorAngle+Dt*(Phase>=5?12.:48.),360.);
    Pose(20,{44,-20,268.6},{0,RotorAngle,0});
    const FVector Dial(281,0,202.645);
    Pose(21,Dial,{0,0,ClockTime*.1});
    Pose(22,Dial,{0,0,ClockTime/120.});
    Pose(23,Dial,{0,0,(Second%60)*6.});
    if (Second!=PreviousSecond)
    {
        const FVector P=GetActorLocation();
        const float Transmission=P.X>315 && P.Y>0 ? .12f+.88f*Slide : 1.f;
        PlayRoomSound(Second%2?"ClockTickWood":"ClockTock",Dial,.19f*Transmission);
    }
    Feedback=FMath::Max(0.f,Feedback-Dt);
    Soundscape(Dt);
    AdvanceVisitor(Dt);
    // Optional standalone integration test. Walk through real collision, feed
    // use events through the normal interaction gates and capture each cue.
    bool TestUse=false;
    bool IgnoreInput=false;
#if WITH_EDITOR
    const bool Rehearsal=FParse::Param(FCommandLine::Get(),TEXT("SalonRehearsal"));
    if (Rehearsal)
    {
        IgnoreInput=true;
        struct FStop { FVector Point; int Aim; int ExpectedPhase; };
        static const FStop Stops[]={
            {{-176,0,161},0,0},{{-98,-57,161},1,1},{{-98,-57,161},-2,2},{{-90,148,161},-1,2},
            {{194,148,161},6,2},{{436,127,161},2,2},
            {{510,200,161},8,3},{{510,325,161},9,3},{{510,75,161},7,3},
            {{436,148,161},-1,4},{{152,148,161},-1,4},{{152,-200,161},4,4},
            {{152,-200,161},5,5},{{650,-200,161},-1,6}
        };
        static int Step=0, Captured=0, ArcadeShots=0;
        static float Hold=0,Timeout=0;
        static bool Recording=false;
        if (Step==0 && !Recording && FParse::Param(FCommandLine::Get(),TEXT("SalonMix")))
        {
            UAudioMixerBlueprintLibrary::StartRecordingOutput(this,44.f);
            Recording=true;
        }
        Timeout+=Dt;
        const bool Finished=Step==UE_ARRAY_COUNT(Stops)-1 && Phase==7 && Departed && Watched && Crossed && Footfalls>12 &&
                            Cleared==3 && ArcadeShots==3 && Captured==3;
        if (Timeout>12 || (!Finished && Step<UE_ARRAY_COUNT(Stops) && !Busy() && Cabinet<0 && Phase!=Stops[Step].ExpectedPhase))
        {
            UE_LOG(LogTemp,Error,TEXT("Rehearsal failed at stop %d phase %d, position %s"),Step,Phase,*GetActorLocation().ToString());
            FPlatformMisc::RequestExit(false);
            return;
        }
        if ((Captured==0 && Visit==EVisit::Watching && Gaze>.04f) ||
            (Captured==1 && Visit==EVisit::Crossing && Pace>.39f) ||
            (Captured==2 && Visit==EVisit::Leaving && Pace>.35f))
        {
            ++Captured;
            FScreenshotRequest::RequestScreenshot(FString::Printf(TEXT("Event_%d.png"),Captured),false,false);
        }
        if (!Busy())
        {
            Hold+=Dt;
            if (Cabinet>=0)
            {
                if (ArcadeShots==Cleared && Stage()==3 && RoundTime>.26f)
                {
                    FScreenshotRequest::RequestScreenshot(FString::Printf(TEXT("Arcade_%d.png"),Cabinet+1),false,false);
                    ++ArcadeShots;
                }
                int Key=-1;
                if (Cabinet==1 && RoundTime>=Goal()*PadSeconds() && Flash<=0) Key=MemoryPad(Score);
                if (Cabinet==2 && Lane!=OpenLane()) Key=Lane<OpenLane()?2:0;
                if (Cabinet==0 && Flash<=0 && FMath::Abs(OrbitAngle())<9) Key=4;
                PlayArcade(Dt,Key);
                Hold=0; Timeout=0;
                return;
            }
            else if (Finished)
            {
                if (Recording)
                {
                    UAudioMixerBlueprintLibrary::StopRecordingOutput(this,EAudioRecordingExportType::WavFile,TEXT("SalonTest"),TEXT(""));
                    Recording=false;
                }
                if (Hold>1.3f)
                {
                    UE_LOG(LogTemp,Display,TEXT("Rehearsal complete: %d wins, %d visits, phase %d, %d footfalls"),Cleared,Captured,Phase,Footfalls);
                    FPlatformMisc::RequestExit(false);
                }
                return;
            }
            else if (Step<UE_ARRAY_COUNT(Stops))
            {
                const FStop& Stop=Stops[Step];
                const FVector Delta=Stop.Point-GetActorLocation();
                const FVector Aim=Stop.Aim==-2?(Hold<.92f?Targets[1]:FVector(353,106,199)):Stop.Aim>=7?FVector(616,75+125*(Stop.Aim-7),143):Stop.Aim==6?FVector(315,148,142):Stop.Aim>=0?Targets[Stop.Aim]:Stop.Point;
                if (Delta.Size()>1)
                {
                    Move(Delta.GetClampedToMaxSize(243*Dt));
                    Hold=0;
                }
                if (FVector::Distance(Aim,GetActorLocation())>2)
                    Look=(Aim-GetActorLocation()).Rotation();
                if (Hold>(Stop.Aim==-2?1.69f:.48f))
                {
                    TestUse=Stop.Aim>=0;
                    if (TestUse && !(AtSwitch() || AtSlider() || CabinetAt()>=0 || Near())) return;
                    ++Step;
                    Hold=Timeout=0;
                }
            }
        }
    }
#endif
    auto Press=[PC,IgnoreInput](FKey K){ return !IgnoreInput && PC->WasInputKeyJustPressed(K); };
    auto Down=[PC,IgnoreInput](FKey K){ return int(!IgnoreInput && PC->IsInputKeyDown(K)); };
    SensitivityHUD=FMath::Max(0.f,SensitivityHUD-Dt);
    const bool More=Press(EKeys::MouseScrollUp)||Press(EKeys::Equals)||Press(EKeys::Add);
    const bool Less=Press(EKeys::MouseScrollDown)||Press(EKeys::Hyphen)||Press(EKeys::Subtract);
    if ((More || Less) && Cabinet<0)
    {
        Sensitivity=FMath::Clamp(Sensitivity+int(More)-int(Less),1,25);
        GConfig->SetInt(TEXT("Darkroom.Controls"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
        GConfig->Flush(false,GGameUserSettingsIni);
        SensitivityHUD=2.4f;
    }
    if (Press(EKeys::R))
    {
        UGameplayStatics::OpenLevel(this,FName(TEXT("/Engine/Maps/Entry")));
        return;
    }
    if (Press(EKeys::V) && Tape)
    {
        TapeOn=!TapeOn;
        Eye->AddOrUpdateBlendable(Tape,TapeOn?1.f:0.f);
    }
    if (Busy()) { UpdateAction(Dt); return; }
    if (Phase==7) return;
    const bool Use=TestUse || Press(EKeys::E)||Press(EKeys::LeftMouseButton);
    if (Cabinet>=0)
    {
        if (Press(EKeys::Tab)) { Cabinet=-1; return; }
        const int Key=Press(EKeys::A)||Press(EKeys::Left)?0:Press(EKeys::W)||Press(EKeys::Up)?1:
            Press(EKeys::D)||Press(EKeys::Right)?2:Press(EKeys::S)||Press(EKeys::Down)?3:
            Use||Press(EKeys::SpaceBar)?4:-1;
        PlayArcade(Dt,Key);
        return;
    }
    if (Press(EKeys::F)) Torch->ToggleVisibility();
    float X,Y;
    PC->GetInputMouseDelta(X,Y);
#if WITH_EDITOR
    if (Rehearsal) X=Y=0;
#endif
    const float Gain=.15f*FMath::Pow(1.2f,float(Sensitivity-6));
    Look.Yaw+=X*Gain;
    Look.Pitch=FMath::Clamp(Look.Pitch+Y*Gain,-82.,82.);
    SetActorRotation(Look);
    FVector Dir(Down(EKeys::W)-Down(EKeys::S),Down(EKeys::D)-Down(EKeys::A),0);
    const double Speed=Down(EKeys::LeftShift)?465.:255.;
    Move(FRotator(0,Look.Yaw,0).RotateVector(Dir.GetSafeNormal())*Speed*FMath::Min(Dt,.1f));
    if (!Use) return;
    if (CabinetAt()>=0) { BeginArcade(CabinetAt()); return; }
    if (AtSwitch()) { StartAction(2); return; }
    if (AtSlider())
    {
        if (!Opening || FMath::Abs(GetActorLocation().X-315)>31) StartAction(6);
        return;
    }
    if (Near()) StartAction(Phase);
}

void ASalonHUD::DrawHUD()
{
    Super::DrawHUD();
#if WITH_EDITOR
    if (FParse::Param(FCommandLine::Get(),TEXT("SalonProof")) || FParse::Param(FCommandLine::Get(),TEXT("ArcadeProof"))) return;
#endif
    auto* P=Cast<ASalonPawn>(GetOwningPawn());
    if (!P || !Canvas) return;
    const float W=Canvas->SizeX,H=Canvas->SizeY,S=FMath::Min(W/1280.f,H/720.f);
    const FLinearColor Paper(1,.86f,.65f), Mint(.27f,.92f,.77f);
    if (!P->Ready) { DrawText(TEXT("Salon.bin — ошибка загрузки"),Paper,30,30); return; }
    if (P->Cabinet>=0) { DrawArcade(P,W,H,S); return; }
    static const TCHAR* Tasks[]={
        TEXT("Перевернуть табличку на входе"),TEXT("Взять игровую кассету на стойке"),
        TEXT("Включить питание слева в игровом зале"),TEXT("Сыграть по шифру со стойки"),
        TEXT("Сдвинуть стеллаж с играми за кассой"),TEXT("Открыть дверь 04"),
        TEXT("Дойти до конца коридора"),TEXT("Смена окончена     R   Начать заново")};
    if (P->Busy()) return;
    DrawRect({.014f,.012f,.015f,.73f},24*S,24*S,510*S,68*S);
    DrawText(FString::Printf(TEXT("СМЕНА  04       /       АВТОМАТЫ  %d из 3"),P->Cleared),Paper,40*S,34*S,nullptr,1.05f*S);
    const TCHAR* Task=Tasks[P->Phase];
    if (P->Phase==2 && P->GetActorLocation().X<310 && !P->Passable()) Task=TEXT("Открыть дверь игрового зала");
    if (P->Phase==4 && P->GetActorLocation().X>310) Task=TEXT("Вернуться к стеллажу с играми");
    DrawText(Task,Paper,40*S,56*S,nullptr,1.32f*S);
    if (P->SensitivityHUD>0)
    {
        DrawRect({.01f,.012f,.014f,.79f},W-403*S,24*S,379*S,65*S);
        DrawText(FString::Printf(TEXT("Мышь  %d / 25    Колесо или + / -"),P->Sensitivity),Paper,W-386*S,34*S,nullptr,1.18f*S);
        for(int i=0;i<25;i++) DrawRect(i<P->Sensitivity?Mint:FLinearColor(.1f,.12f,.12f),W-(386-14*i)*S,66*S,11*S,7*S);
    }
    if (P->Phase==7) return;
    DrawRect(Paper,W*.5f-2,H*.5f-2,4,4);
    FString Prompt;
    if (P->CabinetAt()>=0)
        Prompt=P->CabinetAt()==3?TEXT("[ E ]  Тренировка"):P->Phase<2?TEXT("Нужна кассета"):
            P->Phase>=4?TEXT("Замок открыт"):!P->Powered?TEXT("Включите питание у двери"):TEXT("[ E ]  Вставить кассету");
    else if (P->AtSwitch()) Prompt=P->Powered?TEXT("[ E ]  Выключить питание"):TEXT("[ E ]  Включить питание");
    else if (P->AtSlider()) Prompt=!P->Passable()?TEXT("[ E ]  Открыть"):FMath::Abs(P->GetActorLocation().X-315)<=31?TEXT("Отойдите от проёма"):TEXT("[ E ]  Закрыть");
    else if (P->Near()) Prompt=TEXT("[ E ]");
    if (P->Feedback>0) Prompt=P->Notice;
    if (!Prompt.IsEmpty())
    {
        float Width,Height; GetTextSize(Prompt,Width,Height,nullptr,1.45f*S);
        DrawRect({.007f,.011f,.015f,.85f},(W-Width)/2-15*S,H*.77f-8*S,Width+30*S,Height+16*S);
        DrawText(Prompt,Mint,(W-Width)/2,H*.77f,nullptr,1.45f*S);
    }
}
