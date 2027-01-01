#include "Salon.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Components/PrimitiveComponent.h"
#include "Materials/MaterialInstanceDynamic.h"

namespace
{
    float Ease(float T)
    {
        T=FMath::Clamp(T,0.f,1.f);
        return T*T*(3-2*T);
    }
    constexpr float Seconds[]={1.04f,.84f,.22f,2.4f,2.25f,1.03f,.87f};
}

// Vertex buffers use absolute room coordinates. Rotate each complete assembly,
// including decals, about its hinge and never accumulate per-frame offsets.
void ASalonPawn::Pose(int Id,FVector Pivot,FRotator Angle,FVector Delta,float Scale)
{
    const FQuat Q=Angle.Quaternion();
    const FTransform Transform(Q,Pivot+Delta-Q.RotateVector(Pivot*Scale),FVector(Scale));
    for (auto* Part:Groups.FindChecked(Id)) Part->SetWorldTransform(Transform);
}

bool ASalonPawn::AtSwitch() const
{
    if (!Ready || Busy() || Phase<2 || Phase>4) return false;
    const FVector P=GetActorLocation(), D=Targets[2]-P;
    return P.X>330 && P.Y>8 && D.Size()<170 && (Look.Vector()|D.GetSafeNormal())>.82;
}

bool ASalonPawn::AtSlider() const
{
    const FVector P=GetActorLocation();
    const FVector D=FVector(315,148,142)-P;
    return D.Size()<180 && P.Y>24 && P.Y<269 && FVector::DotProduct(D.GetSafeNormal(),Look.Vector())>.52;
}

void ASalonPawn::Animate(int Id,float T)
{
    const float A=Ease(T);
    switch(Id)
    {
    case 0:
    {
        const FVector Axis(-255,0,236);
        const float Swing=180*A+4*FMath::Sin(T*4*PI)*FMath::Square(FMath::Sin(T*PI));
        const float Sway=1.5f*FMath::Sin(T*4*PI)*FMath::Sin(T*PI);
        const FRotator Rotation(Sway,Swing,0);
        for (int Part : {7,19,5}) Pose(Part,Axis,Rotation);
        Pose(6,Axis,FRotator(-Sway,Swing-180,0));
        Show(5,true);
        Show(6,true);
        break;
    }
    case 1:
    {
        const FVector Base(-6,-57,97);
        const FVector End=GetActorLocation()+Look.RotateVector({44,8,-27});
        Pose(4,Base,{37*A,8*A,-7*A},(End-Base)*A+FVector(0,0,36*FMath::Sin(PI*A)));
        Show(4,T<1);
        break;
    }
    case 2:
        Pose(8,{436,12,141},{0,0,-68*A});
        SetLabPower(A>.52f);
        break;
    case 4:
        Show(2,true);
        Show(13,true);
        // Clear the jamb first, then travel parallel to the wall.
        Pose(1,FVector::ZeroVector,FRotator::ZeroRotator,
            {-34*Ease(T/.32f),183*Ease((T-.32f)/.68f),0});
        Show(1,true);
        break;
    case 5:
        Pose(2,{286,-269,0},{0,-97*A,0});
        break;
    case 6:
        Slide=Opening?FMath::Lerp(SlideFrom,1.f,A):1-A;
        Pose(10,FVector::ZeroVector,FRotator::ZeroRotator,{0,160*Slide,0});
        break;
    }
}

void ASalonPawn::StartAction(int Id)
{
    if (Id==3 || (Id==4 && Cleared!=3)) return;
    if (Id==4 && GetActorLocation().X>159)
    {
        Notice=TEXT("Отступите на шаг от стеллажа");
        Feedback=1.6f;
        return;
    }
    SwitchingOff=Id==2 && Powered;
    Action=Id;
    Elapsed=0;
    if (Id==6) { SlideFrom=Slide; Opening=!Opening; }
    const FVector At=Id==6?FVector(315,148,140):Targets[Id];
    if (Id==2 || Id==5) PlayRoomSound("Click",At,.49f,Id==2?1.f:.74f);
    else PlayRoomSound("Foley",At,Id==1?.25f:.38f,Id==6?.86f:1.04f);
}

void ASalonPawn::UpdateAction(float Dt)
{
    Elapsed+=Dt;
    if (Action<0) return;
    const int Id=Action;
    const float T=FMath::Min(1.f,Elapsed/Seconds[Id]);
    Animate(Id,Id==2 && SwitchingOff?1-T:T);
    if (T<1) return;
    Elapsed=0;
    Action=-1;
    if (Id==6) return;
    if (Id==2) { if (Phase<4) Phase=Powered?3:2; return; }
    if (Id==4)
    {
        HideVisitor();
        Walls.FindOrAdd(0).Add(FBox(FVector(186,-128,0),FVector(249,94,240)));
    }
    ++Phase;
}
