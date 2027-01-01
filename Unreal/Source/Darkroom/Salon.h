#pragma once
#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/Pawn.h"
#include "GameFramework/HUD.h"
#include "Salon.generated.h"

UCLASS()
class ASalonMode : public AGameModeBase
{
    GENERATED_BODY()
public:
    ASalonMode();
};

UCLASS()
class ASalonHUD : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
    void DrawArcade(class ASalonPawn* P,float W,float H,float S);
};

UCLASS()
class ASalonPawn : public APawn
{
    GENERATED_BODY()
public:
    ASalonPawn();
    virtual void BeginPlay() override;
    void BuildRoom();
    virtual void Tick(float DeltaSeconds) override;
    bool Near() const;
    bool AtSlider() const;
    bool AtSwitch() const;
    bool Powered=false;
    int CabinetAt() const;
    int Cabinet=-1, Cleared=0, Score=0, Lane=1, LastPad=-1;
    float RoundTime=0, Feedback=0, Flash=0;
    FString Notice;
    int Sensitivity=12;
    float SensitivityHUD=5.f;
    int Levels[4]={0,0,0,0};
    int Stage() const { return Levels[Cabinet]; }
    int Goal() const;
    float GateSeconds() const { return 1.5f-.25f*Stage(); }
    float PadSeconds() const { return .84f-.11f*Stage(); }
    float SectorWidth() const { return 30.f-5.f*Stage(); }
    float OrbitAngle() const;
    int MemoryPad(int Step) const;
    int OpenLane() const;
    void PlayArcade(float Dt,int Input);
    void BeginArcade(int Id);
    void EndArcade(bool Won);
    bool Passable() const { return Slide>=1; }
    bool Sealed() const { return Slide==0 && !Opening; }
    bool Busy() const { return Action>=0; }
    bool Ready = false;
    int32 Phase = 0;
private:
    bool LoadSalon();
    void Pose(int Id,FVector Pivot,FRotator Angle,FVector Delta=FVector::ZeroVector,float Scale=1);
    void Animate(int Id,float T);
    enum class EVisit : uint8 {Quiet, Watching, Retreating, Crossing, Leaving};
    EVisit Visit=EVisit::Quiet;
    bool Watched=false, Crossed=false, Departed=false, Reversed=false;
    float Pace=0, Gaze=0, Rest=0, Lean=0, Dwell=0;
    float ArmedAt=0, ExitAt=0, NoticeDelay=0, CrossingDelay=0;
    FVector VisitorPosition=FVector::ZeroVector;
    void AdvanceVisitor(float Dt);
    void HideVisitor();
    bool VisiblePoint(FVector Point,float Angle) const;
    void StageVisitor(FVector At,float Yaw,float Tilt=0,float Stride=0,float Glance=0);
    UPROPERTY() TObjectPtr<class UAudioComponent> Hum;
    UPROPERTY() TObjectPtr<class UAudioComponent> Rain;
    UPROPERTY() TMap<FName,TObjectPtr<class USoundWave>> Sounds;
    void StartAmbience();
    void PlayRoomSound(FName Name,FVector At,float Volume,float Pitch=1);
    void Soundscape(float Dt);
    double ClockTime=0, RotorAngle=0;
    float StepDistance=0, Tension=0;
    FVector PreviousPosition=FVector::ZeroVector;
    int Footfalls=0;
    void StartAction(int Id);
    void UpdateAction(float Dt);
    UPROPERTY() TObjectPtr<class UMaterialInstanceDynamic> Tape;
    int Action=-1;
    float Elapsed=0, Slide=.35f, SlideFrom=.35f;
    bool SwitchingOff=false, Opening=false, TapeOn=true;
    void Show(int32 Id, bool Visible);
    void Move(FVector Delta);
    TArray<FVector> Targets;
    TMap<int32,TArray<class UPrimitiveComponent*>> Groups;
    TMap<int32,TArray<FBox>> Walls;
    class UCameraComponent* Eye = nullptr;
    class USpotLightComponent* Torch = nullptr;
    class UPointLightComponent* Lab = nullptr;
    UPointLightComponent* LabFill = nullptr;
    class UMaterialInstanceDynamic* StripMaterial = nullptr;
    UPROPERTY() TArray<TObjectPtr<UMaterialInstanceDynamic>> Symbols;
    void UpdateSymbols();
    void SetLabPower(bool Power);
    FRotator Look = FRotator(-2.2,19,0);
};
