#include "Salon.h"
#include "Engine/Canvas.h"
#include "Materials/MaterialInstanceDynamic.h"

namespace
{
    constexpr int Sequence[]={1,2,0};

    const TCHAR* Titles[]={TEXT("ОРБИТА"),TEXT("КВАНТ"),TEXT("ВЕКТОР"),TEXT("ОРБИТА    /    ТРЕНИРОВКА")};
    constexpr int Goals[]={2,3,4,2};
}

int ASalonPawn::Goal() const
{
    return Goals[Cabinet]+Stage();
}

int ASalonPawn::CabinetAt() const
{
    if (!Ready || Busy() || Cabinet>=0) return -1;
    const FVector P=GetActorLocation();
    int Found=-1;
    double Best=.87;
    for(int i=0;i<4;++i)
    {
        const FVector Target=i==3?FVector(-152,283,143):FVector(616,75+125*i,143);
        const FVector D=Target-P;
        const double Facing=Look.Vector()|D.GetSafeNormal();
        if (D.Size()<179 && Facing>Best && (i==3?P.Y<280:P.X>430 && P.X<610))
        {
            Best=Facing;
            Found=i;
        }
    }
    return Found;
}

void ASalonPawn::BeginArcade(int Id)
{
    if (Id!=3 && (Phase!=3 || !Powered)) return;
    Cabinet=Id;
    Score=0; Lane=1; LastPad=-1;
    Flash=RoundTime=Feedback=0;
    PlayRoomSound("Foley",GetActorLocation(),.23f,1.25f);
}

void ASalonPawn::EndArcade(bool Won)
{
    if (Won && Stage()<3)
    {
        ++Levels[Cabinet];
        UE_LOG(LogTemp,Display,TEXT("Cabinet %d level %d"),Cabinet,Stage()+1);
        BeginArcade(Cabinet);
        RoundTime=-1.15f;
        return;
    }
    if (Won) Levels[Cabinet]=0;
    if (!Won)
        Notice=TEXT("Попробуйте ещё раз    /    Прогресс сохранён");
    else if (Cabinet==3)
        Notice=TEXT("Тренировка пройдена");
    else if (Cabinet!=Sequence[Cleared])
    {
        Cleared=0;
        Notice=TEXT("Неверный порядок. Проверьте царапины на стойке");
        Won=false;
    }
    else if (++Cleared==3)
    {
        Phase=4;
        Notice=TEXT("За стойкой щёлкнул замок");
        PlayRoomSound("Motor",Targets[4],.5f,.74f);
    }
    else Notice=FString::Printf(TEXT("Код принят    /    %d из 3"),Cleared);
    PlayRoomSound("Click",GetActorLocation(),.38f,Won?1.52f:.58f);
    UpdateSymbols();
    Cabinet=-1;
    Feedback=3.1f;
}

float ASalonPawn::OrbitAngle() const
{
    return FMath::UnwindDegrees(RoundTime*(114.f+34.f*Stage())-124.f-Score*87.f);
}
int ASalonPawn::MemoryPad(int Step) const
{
    constexpr int Pattern[4][6]={{1,0,2},{3,1,2,0},{0,2,1,0,3},{2,3,0,1,3,2}};
    return Pattern[Stage()][Step%Goal()];
}
int ASalonPawn::OpenLane() const
{
    constexpr int Lanes[4][7]={{2,1,0,1},{0,1,2,0,1},{2,0,2,1,0,2},{0,2,0,1,2,0,2}};
    return Lanes[Stage()][Score];
}

void ASalonPawn::PlayArcade(float Dt,int Input)
{
    if (RoundTime<0) { RoundTime=FMath::Min(0.f,RoundTime+Dt); return; }
    const float Wave=GateSeconds(), Beat=PadSeconds(), Recall=Beat*Goal();
    const float Was=RoundTime;
    RoundTime+=Dt;
    Flash=FMath::Max(0.f,Flash-Dt);
    if (Cabinet==1)
    {
        if (Was<Recall && (Was==0 || int(Was/Beat)!=int(RoundTime/Beat)) && RoundTime<Recall)
            PlayRoomSound("Click",GetActorLocation(),.17f,.85f+.16f*MemoryPad(int(RoundTime/Beat)));
        if (RoundTime<Recall || Input<0 || Input>=4 || Flash>0) return;
        if (Input!=MemoryPad(Score)) { EndArcade(false); return; }
        LastPad=Input;
    }
    else if (Cabinet==2)
    {
        if (Input==0 || Input==2) Lane=FMath::Clamp(Lane+Input-1,0,2);
        if (RoundTime<Wave) return;
        RoundTime-=Wave;
        if (Lane!=OpenLane()) { EndArcade(false); return; }
    }
    else
    {
        if (Input!=4 || Flash>0) return;
        if (FMath::Abs(OrbitAngle())>SectorWidth())
        {
            PlayRoomSound("Click",GetActorLocation(),.25f,.6f);
            Score=0; Flash=.28f; return;
        }
    }
    Flash=.18f;
    PlayRoomSound("Click",GetActorLocation(),.2f,1+.09f*Score);
    if (++Score==Goal()) EndArcade(true);
}

void ASalonHUD::DrawArcade(ASalonPawn* P,float W,float H,float S)
{
    const int Id=P->Cabinet;
    const float Wave=P->GateSeconds(), Beat=P->PadSeconds(), Recall=Beat*P->Goal();
    const float X=W*.5f,Y=H*.5f;
    const FLinearColor Ink(.004,.012,.018),Dim(.026,.091,.105),Amber(1,.47,.09),Mint(.21,.97,.77),Paper(.96,.87,.63);
    const FLinearColor Accent=Id==1?Amber:Mint;
    auto Box=[&](float x,float y,float w,float h,FLinearColor C)
    {
        DrawRect(C,X+x*S,Y+y*S,w*S,h*S);
    };
    auto Line=[&](float x,float y,float xx,float yy,FLinearColor C,float Thick=2)
    {
        DrawLine(X+x*S,Y+y*S,X+xx*S,Y+yy*S,C,Thick*S);
    };
    auto Label=[&](FString T,float x,float y,float Size,FLinearColor C)
    {
        float A,B; GetTextSize(T,A,B,nullptr,Size*S);
        DrawText(T,C,X+x*S-A/2,Y+y*S,nullptr,Size*S);
    };
    DrawRect({0,0,0,.78f},0,0,W,H);
    Box(-444,-314,888,628,Dim); Box(-440,-310,880,620,Ink);
    for(int i=-10;i<=10;i++) Line(i*40,-184,i*40,184,{.012,.034,.038},1);
    for(int i=-4;i<=4;i++) Line(-405,i*40,405,i*40,{.012,.034,.038},1);
    Line(-405,-200,405,-200,Dim); Line(-405,201,405,201,Dim);
    Label(Titles[Id],0,-278,2.6f,Accent);
    for(int i=0;i<P->Goal();i++)
        Box((i-P->Goal()*.5f)*44+3,-222,38,6,i<P->Score?Accent:Dim);
    Label(FString::Printf(TEXT("УР.  %d / 4"),P->Stage()+1),335,-264,1.22f,Paper);
    if (P->RoundTime<0)
    {
        Label(FString::Printf(TEXT("УРОВЕНЬ  %d"),P->Stage()+1),0,-34,3.4f,Accent);
        Label(TEXT("Предыдущий уровень пройден"),0,38,1.45f,Paper);
    }
    else if (Id==1)
    {
        const bool Preview=P->RoundTime<Recall;
        const int Pad=Preview?(FMath::Fmod(P->RoundTime,Beat)<Beat*.74f?P->MemoryPad(int(P->RoundTime/Beat)):-1):
            (P->Flash>0?P->LastPad:-1);
        const TCHAR* Keys[]={TEXT("A"),TEXT("W"),TEXT("D"),TEXT("S")};
        const int CX[]={-116,0,116,0},CY[]={0,-94,0,94};
        for(int i=0;i<4;i++)
        {
            Box(CX[i]-48,CY[i]-39,96,78,i==Pad?Accent:Dim);
            Label(Keys[i],CX[i],CY[i]-24,3,i==Pad?Ink:Paper);
        }
        Label(Preview?FString::Printf(TEXT("Запомните сигналы   /   %d"),P->Goal()):TEXT("Повторите сигналы клавишами W A S D"),0,220,1.65f,Paper);
    }
    else if (Id==2)
    {
        for(int i=-1;i<=1;i++)
        {
            Line(i*132-64,-166,i*132-64,167,Dim);
            if (i+1!=P->OpenLane())
            {
                float y=-155+296*P->RoundTime/Wave;
                Box(i*132-55,y,110,15,Amber);
                for(int j=-2;j<=2;j++) Box(i*132+19*j-3,y+3,6,9,Ink);
            }
        }
        Line(196,-166,196,167,Dim);
        int x=(P->Lane-1)*132;
        for(int i=0;i<6;i++) Box(x-4*i-3,119+i*6,8*i+6,6,Mint);
        Box(x-7,155,14,10,Amber);
        Label(FString::Printf(TEXT("A / D    Проходите через просветы    %d / %d"),P->Score,P->Goal()),0,220,1.65f,Paper);
    }
    else
    {
        for(int a=-180;a<180;a+=3)
        {
            float R=FMath::DegreesToRadians(float(a)),r=FMath::Abs(a)<=P->SectorWidth()?117:128;
            Line(r*FMath::Sin(R),-r*FMath::Cos(R),142*FMath::Sin(R),-142*FMath::Cos(R),r<120?Amber:Dim,4);
        }
        const float R=FMath::DegreesToRadians(P->OrbitAngle());
        const float dx=FMath::Sin(R),dy=-FMath::Cos(R);
        Line(69*dx,69*dy,133*dx,133*dy,Mint,4);
        Box(131*dx-7,131*dy-7,14,14,Mint);
        Label(FString::FromInt(P->Score),0,-34,4.4f,P->Flash>0?Amber:Mint);
        Label(FString::Printf(TEXT("Пробел    Попадания подряд    %d / %d"),P->Score,P->Goal()),0,220,1.55f,Paper);
    }
    Label(TEXT("TAB    Выйти из игры"),0,266,1.13f,Mint);
    for(int i=-305;i<306;i+=4) Box(-438,i,876,1,{0,0,0,.16f});
}

void ASalonPawn::UpdateSymbols()
{
    const FLinearColor Original[]={{.76f,.27f,.055f},{.16f,.5f,.42f},{.71f,.075f,.052f}};
    for(int i=0;i<Symbols.Num();++i)
    {
        if (!Symbols[i]) continue;
        bool Accepted=false;
        for(int j=0;j<Cleared;++j) Accepted|=Sequence[j]==i;
        Symbols[i]->SetVectorParameterValue("Tint",Accepted?FLinearColor(.12f,1.f,.47f):Original[i]);
        Symbols[i]->SetScalarParameterValue("Glow",Powered?(Accepted?1.65f:.7f):.04f);
    }
}
