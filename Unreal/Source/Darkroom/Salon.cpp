#include "Misc/ConfigCacheIni.h"
#include "Salon.h"
#include "Camera/CameraComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/SpotLightComponent.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Engine/Texture2D.h"
#include "Engine/Canvas.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/FileHelper.h"
#include "ProceduralMeshComponent.h"
#include "Serialization/MemoryReader.h"

#if WITH_EDITOR
#include "Editor.h"
#include "LevelEditorViewport.h"
#include "EngineUtils.h"
#include "Containers/Ticker.h"
#endif

class FDarkroomModule : public FDefaultGameModuleImpl
{
#if WITH_EDITOR
    FTSTicker::FDelegateHandle PreviewHandle;
    FDelegateHandle MapHandle;

    void SchedulePreview()
    {
        FTSTicker::GetCoreTicker().RemoveTicker(PreviewHandle);
        PreviewHandle = FTSTicker::GetCoreTicker().AddTicker(
            FTickerDelegate::CreateLambda([](float)
            {
                if (!GEditor || !GCurrentLevelEditingViewportClient) return true;
                UWorld* World = GEditor->GetEditorWorldContext().World();
                if (!World || World->WorldType != EWorldType::Editor) return true;
                if (GEditor->PlayWorld || World->GetMapName()!=TEXT("Entry")) return false;
                for (TActorIterator<ASalonPawn> It(World); It; ++It) return false;

                // Never save the preview in the engine map or duplicate it into PIE.
                FActorSpawnParameters Params;
                Params.ObjectFlags = RF_Transient | RF_DuplicateTransient;
                Params.bHideFromSceneOutliner = true;
                ASalonPawn* Preview = World->SpawnActor<ASalonPawn>(
                    FVector(-236,-186,161),FRotator(-2.2,19,0),Params);
                if (!Preview) return false;
                Preview->bIsEditorOnlyActor = true;
                Preview->BuildRoom();
                GCurrentLevelEditingViewportClient->SetViewLocation(Preview->GetActorLocation());
                GCurrentLevelEditingViewportClient->SetViewRotation(Preview->GetActorRotation());
                // Game View hides editor-only actors, including this preview.
                GCurrentLevelEditingViewportClient->SetGameView(false);
                GCurrentLevelEditingViewportClient->EngineShowFlags.SetBillboardSprites(false);
                GEditor->RedrawLevelEditingViewports();
                return false;
            }),0.5f);
    }

public:
    virtual void StartupModule() override
    {
        if (!GIsEditor || IsRunningCommandlet()) return;
        MapHandle = FEditorDelegates::OnMapOpened.AddLambda(
            [this](const FString&,bool){ SchedulePreview(); });
        SchedulePreview();
    }
    virtual void ShutdownModule() override
    {
        FEditorDelegates::OnMapOpened.Remove(MapHandle);
        FTSTicker::GetCoreTicker().RemoveTicker(PreviewHandle);
    }
#endif
};

IMPLEMENT_PRIMARY_GAME_MODULE(FDarkroomModule, Darkroom, "Darkroom");

ASalonMode::ASalonMode()
{
    DefaultPawnClass = ASalonPawn::StaticClass();
    HUDClass = ASalonHUD::StaticClass();
}

ASalonPawn::ASalonPawn()
{
    PrimaryActorTick.bCanEverTick = true;
    Eye = CreateDefaultSubobject<UCameraComponent>("Eye");
    SetRootComponent(Eye);
    Eye->FieldOfView = 96;
    Eye->PostProcessSettings.bOverride_BloomIntensity=true;
    Eye->PostProcessSettings.BloomIntensity=.16f;
    Eye->PostProcessSettings.bOverride_ScreenSpaceReflectionIntensity=true;
    Eye->PostProcessSettings.ScreenSpaceReflectionIntensity=0.f;
    Torch = CreateDefaultSubobject<USpotLightComponent>("Torch");
    Torch->SetupAttachment(Eye);
    Torch->SetIntensity(4500);
    Torch->SetOuterConeAngle(27);
    Torch->SetVisibility(false);
}

void ASalonPawn::Show(int32 Id, bool Visible)
{
    for (auto* Part : Groups.FindOrAdd(Id)) Part->SetVisibility(Visible);
}

namespace
{
    FLinearColor Paint(int RGB)
    {
        return FLinearColor::FromSRGBColor(FColor(RGB>>16,RGB>>8,RGB));
    }

    template<typename T>
    T* Surface(const FString& Name)
    {
        return LoadObject<T>(nullptr,*(TEXT("/Game/Surfaces/")+Name+TEXT(".")+Name));
    }

    UMaterialInstanceDynamic* FinishMesh(UProceduralMeshComponent* Mesh,int Kind,int RGB,const FString& Name)
    {
        const bool Photo=Name==TEXT("Archive") || Kind==60 || Kind==61;
        const bool Pbr=!Photo && !Name.IsEmpty();
        auto* Base=Surface<UMaterialInterface>(Pbr?TEXT("M_pbr"):Photo?TEXT("M_paper"):TEXT("M_plain"));
        if (!Base) return nullptr;
        auto* Mat=UMaterialInstanceDynamic::Create(Base,Mesh);
        FLinearColor Tint=Paint(RGB);
        float Glow=0, Rough=.73f, Metal=0;
        if (!Name.IsEmpty())
        {
            auto* Texture=Surface<UTexture2D>(Name);
            if (!Texture) return nullptr;
            Mat->SetTextureParameterValue("Albedo",Texture);
        }
        if (Pbr)
        {
            FString Normal=Name.Replace(TEXT("_Diffuse"),TEXT("_nor_gl")).Replace(TEXT("_diff_1k"),TEXT("_nor_gl_1k"));
            FString Mask=Normal.Replace(TEXT("_nor_gl"),Name.StartsWith(TEXT("potted_plant"))?TEXT("_rough"):TEXT("_arm"));
            auto* Relief=Surface<UTexture2D>(Normal);
            auto* ARM=Surface<UTexture2D>(Mask);
            if (!Relief || !ARM) return nullptr;
            Mat->SetTextureParameterValue("Relief",Relief);
            Mat->SetTextureParameterValue("ARM",ARM);
            Rough=1;
            float Bump=.58f;
            if (Kind==40 || Kind==39) { Tint=FLinearColor::White; Bump=.57f; }
            else if (Kind==1) { Tint=FLinearColor(.73,.76,.76); Rough=.78f; Bump=.35f; }
            else if (Kind==2 || Kind==46) { Tint=Tint*2.88f+FLinearColor(.21,.21,.21); Rough=.78f; }
            else if (Kind==3 || Kind==13) Tint=Tint*1.35f+FLinearColor(.38,.38,.38);
            else if (Kind==45 || Kind==48) Tint=Tint*2.3f+FLinearColor(.3,.3,.3);
            else { Tint*=3.6f; Bump=.11f; }
            if (Kind==62 || Kind==63 || Kind==66) { Tint=FLinearColor::White; Bump=.74f; Rough=Kind==62?1.f:.53f; Metal=Kind==63?.78f:0.f; }
            if (Kind==57) Bump=.055f;
            if (Kind==13) Bump=.35f;
            if (Kind==10 || Kind==47) { Metal=.72f; Rough=.72f; }
            if (Kind==11 || Kind==44) Rough=.69f;
            if (Kind==51) { Rough=.37f; Bump=.24f; Tint=FLinearColor(.16,.19,.22); }
            Mat->SetScalarParameterValue("Bump",Bump);
        }
        if (Photo) { Tint=FLinearColor(.89,.84,.76); Rough=Kind==60?.61f:.78f; }
        if (Kind==70) { Rough=.41f; Metal=.62f; }
        if (Kind==64 || Kind==65) Rough=.18f;
        if (Kind==65) Glow=.14f;
        if (Kind==43)
        {
            if (RGB==0xd9c6a4) { Tint*=.17f; Glow=.58f; }
            else if (RGB==0xffdda2) { Tint*=.22f; Glow=2.1f; }
            else Glow=.68f;
        }
        if (Kind==8) Glow=.84f;
        if (Kind==8 && RGB==0xff301b) { Glow=0; Tint*=.12f; }
        if (Kind==7 || Kind==9 || Kind==58) Glow=.78f;
        Mat->SetVectorParameterValue("Tint",Tint);
        Mat->SetScalarParameterValue("Glow",Glow);
        Mat->SetScalarParameterValue("Rough",Rough);
        Mat->SetScalarParameterValue("Metal",Metal);
        return Mat;
    }
}

bool ASalonPawn::LoadSalon()
{
    TArray<uint8> Bytes;
    if (!FFileHelper::LoadFileToArray(Bytes, *(FPaths::ProjectContentDir()/TEXT("Salon/Salon.bin")))) return false;
    FMemoryReader In(Bytes);
    auto Int = [&](){ int32 N = 0; In << N; return N; };
    auto Real = [&](){ float N = 0; In << N; return N; };
    auto Vector = [&](){ FVector V; V.X = Real(); V.Y = Real(); V.Z = Real(); return V; };
    auto ReadString = [&]()
    {
        const int Length=Int();
        if (Length<0 || Length>4096 || Length>In.TotalSize()-In.Tell()) { In.SetError(); return FString(); }
        TArray<char> S;
        S.SetNumZeroed(Length+1);
        In.Serialize(S.GetData(),Length);
        return FString(UTF8_TO_TCHAR(S.GetData()));
    };
    if (Int() != 507) return false;
    for (int i=0; i<6; ++i) Targets.Add(Vector());
    TArray<FString> Rows;
    TMap<FString,FVector4> Glyphs;
    TMap<FString,FVector2D> Dimensions;
    if (!FFileHelper::LoadFileToStringArray(Rows,*(FPaths::ProjectContentDir()/TEXT("Salon/Plates.txt")))) return false;
    for (const FString& Row : Rows)
    {
        TArray<FString> Cells;
        if (Row.ParseIntoArray(Cells,TEXT("|"))!=7) return false;
        Dimensions.Add(Cells[0], FVector2D(FCString::Atod(*Cells[5]),FCString::Atod(*Cells[6])));
        Glyphs.Add(Cells[0],FVector4(FCString::Atoi(*Cells[1]),FCString::Atoi(*Cells[2]),
                                     FCString::Atoi(*Cells[3]),FCString::Atoi(*Cells[4])));
    }
    auto* Ink=Surface<UMaterialInterface>(TEXT("M_paper"));
    auto* Stock=Surface<UTexture2D>(TEXT("Plates"));
    if (!Ink || !Stock) return false;
    int LabelCount=0;

    struct FBatch
    {
        TArray<FVector> P, N;
        TArray<FVector2D> UV;
        TArray<int32> I;
        int Group=0, RGB=0, Finish=0;
        FString Map;
    };
    TMap<FString, FBatch> Batches;
    while (!In.AtEnd())
    {
        const int Kind = Int();
        if (!Kind) break;
        const int Id = Int();
        if (Id<0 || Id>26) return false;
        if (Kind==1)
        {
            const FVector Center = Vector();
            const FVector Radius = Vector();
            if (Center.Z+Radius.Z>22 && Center.Z-Radius.Z<178)
                Walls.FindOrAdd(Id).Add(FBox(Center-Radius,Center+Radius));
        }
        else if (Kind==2)
        {
            const FVector P = Vector();
            const float Yaw = Real();
            Real(); Int(); // Dimensions and ink colour now come from the physical stock.
            const FString Text=ReadString();
            auto Print=[&](const FString& Word,int Group)
            {
                const FVector4* Rect=Glyphs.Find(Word);
                if (!Rect) return false;
                const FVector4 R=*Rect;
                const FVector N=FRotator(0,Yaw,0).Vector();
                const FVector Center=P+N*.055;
                const auto Span=Dimensions.FindChecked(Word);
                const FVector Right=FVector::CrossProduct(N,FVector::UpVector)*(.5*Span.X);
                const FVector Up=FVector::UpVector*(.5*Span.Y);
                const double X=R.X/4096.,Y=R.Y/2048.,U=(R.X+R.Z)/4096.,V=(R.Y+R.W)/2048.;
                auto* Label=NewObject<UProceduralMeshComponent>(this);
                Label->SetCollisionEnabled(ECollisionEnabled::NoCollision);
                Label->SetCastShadow(false);
                Label->CreateMeshSection(0,{Center-Right+Up,Center+Right+Up,Center+Right-Up,Center-Right-Up},
                    {0,2,1,0,3,2},{N,N,N,N},{{X,Y},{U,Y},{U,V},{X,V}},TArray<FColor>(),{},false);
                auto* PaintMat=UMaterialInstanceDynamic::Create(Ink,Label);
                PaintMat->SetTextureParameterValue("Albedo",Stock);
                PaintMat->SetVectorParameterValue("Tint",FLinearColor::White);
                PaintMat->SetScalarParameterValue("Glow",0);
                PaintMat->SetScalarParameterValue("Rough",.71f);
                Label->SetMaterial(0,PaintMat);
                Label->SetVisibility(Group!=6);
                Label->RegisterComponent();
                Groups.FindOrAdd(Group).Add(Label);
                return true;
            };
            if (!Print(Text,Id) || (Id==5 && !Print(TEXT("Закрыто"),6))) return false;
            ++LabelCount;
        }
        else if (Kind==3)
        {
            const int Count = Int();
            if (Count<0 || Count>10000000) return false;
            TArray<FVector> P,N;
            TArray<FVector2D> UV;
            for (int i=0; i<Count; ++i)
            {
                P.Add(Vector()); N.Add(Vector());
                const float U=Real();
                UV.Emplace(U,Real());
            }
            const int Slots = Int();
            if (Slots<0 || Slots>1024) return false;
            for (int s=0; s<Slots; ++s)
            {
                const int RGB = Int();
                const int Finish=Int();
                FString Texture=ReadString();
                FBatch& Batch=Batches.FindOrAdd(FString::Printf(TEXT("%d/%d/%d/%s"),Id,RGB,Finish,*Texture));
                Batch.Group=Id; Batch.RGB=RGB; Batch.Finish=Finish; Batch.Map=Texture;
                const int Num = Int();
                if (Num<0 || Num%3 || Num>In.TotalSize()/4) return false;
                TArray<int32> Map;
                Map.Init(INDEX_NONE,Count);
                for (int i=0; i<Num; i+=3)
                {
                    int32 Face[3];
                    for (int j=0; j<3; ++j)
                    {
                        const int K = Int();
                        if (!Map.IsValidIndex(K)) return false;
                        if (Map[K]==INDEX_NONE)
                        {
                            Map[K]=Batch.P.Add(P[K]);
                            Batch.N.Add(N[K]);
                            Batch.UV.Add(UV[K]);
                        }
                        Face[j]=Map[K];
                    }
                    Batch.I.Add(Face[0]); Batch.I.Add(Face[2]); Batch.I.Add(Face[1]);
                }
            }
        }
        else return false;
        if (In.IsError()) return false;
    }
    if (!Groups.Contains(5) || Batches.IsEmpty()) return false;
    UE_LOG(LogTemp,Display,TEXT("Darkroom: %d physical print faces plus closed sign"),LabelCount);
    Symbols.SetNum(3);
    TMap<int32,UProceduralMeshComponent*> Meshes;
    for (auto& Pair : Batches)
    {
        FBatch& B = Pair.Value;
        if (B.Finish==38 || B.I.IsEmpty()) continue;
        const int Id = B.Group;
        auto*& Mesh = Meshes.FindOrAdd(Id);
        if (!Mesh)
        {
            Mesh = NewObject<UProceduralMeshComponent>(this);
            if (Id>=20) Mesh->SetCastShadow(false);
            Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
            Mesh->RegisterComponent();
            Groups.FindOrAdd(Id).Add(Mesh);
        }
        const int Slot = Mesh->GetNumSections();
        TArray<FProcMeshTangent> Tangents;
        Tangents.SetNum(B.P.Num());
        for (int i=0;i<B.I.Num();i+=3)
        {
            const int A=B.I[i],D=B.I[i+1],C=B.I[i+2];
            const FVector E=B.P[D]-B.P[A], F=B.P[C]-B.P[A];
            const FVector2D U=B.UV[D]-B.UV[A],V=B.UV[C]-B.UV[A];
            const double Det=U.X*V.Y-U.Y*V.X;
            if (FMath::Abs(Det)<1.e-12) continue;
            const FVector T=(E*V.Y-F*U.Y)/Det, Y=(F*U.X-E*V.X)/Det;
            for (int K : {A,D,C})
            {
                const FVector X=FVector::VectorPlaneProject(T,B.N[K]).GetSafeNormal();
                Tangents[K]=FProcMeshTangent(X,((B.N[K]^X)|Y)<0);
            }
        }
        Mesh->CreateMeshSection(Slot,B.P,B.I,B.N,B.UV,TArray<FColor>(),Tangents,false);
        auto* Mat=FinishMesh(Mesh,B.Finish,B.RGB,B.Map);
        if (!Mat) return false;
        if (B.Finish>=67 && B.Finish<=69) Symbols[B.Finish-67]=Mat;
        if (B.Finish==8 && B.RGB==0xff301b) StripMaterial=Mat;
        Mesh->SetMaterial(Slot,Mat);
    }
    for (int Id : {1,2,3,4,5,6,7,8,10,11,12,13,14,15,16,17,18,19,20,21,22,23})
        if (!Groups.Contains(Id)) return false;
    for (int Id : {2,3,9,11,12,13,14,15,16,17,18,24,25,26}) Show(Id,false);
    Pose(10,FVector::ZeroVector,FRotator::ZeroRotator,{0,56,0});
    return true;
}

void ASalonPawn::BeginPlay()
{
    Super::BeginPlay();
    GConfig->GetInt(TEXT("Darkroom.Controls"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
    Sensitivity=FMath::Clamp(Sensitivity,1,25);
    SetActorLocationAndRotation(FVector(-236,-186,161),Look);
    BuildRoom();
}

void ASalonPawn::BuildRoom()
{
    if (Ready) return;
    Ready = LoadSalon();
    if (!Ready)
    {
        UE_LOG(LogTemp,Error,TEXT("Darkroom: failed to load Content/Salon/Salon.bin"));
        return;
    }
    UE_LOG(LogTemp,Display,TEXT("Darkroom: loaded salon, %d targets in %s"), Targets.Num(), *GetWorld()->GetName());
    auto Light = [&](FVector P,FColor C,float Power,float Range)
    {
        auto* L = NewObject<UPointLightComponent>(this);
        L->SetWorldLocation(P);
        L->SetLightColor(FLinearColor::FromSRGBColor(C));
        L->SetIntensity(Power);
        L->SetAttenuationRadius(Range);
        L->SetSourceRadius(9);
        L->SetSoftSourceRadius(19);
        L->SetSpecularScale(.72f);
        L->RegisterComponent();
        return L;
    };
    Light({-241,125,203},{146,187,209},1850,620);
    Light({-24,-242,150},{255,198,134},535,318);
    Light({106,155,219},{255,229,190},1180,525);
    Light({45,-194,219},{255,216,157},820,410);
    Light({167,66,266},{254,224,182},385,354)->SetCastShadows(false);
    Light({181,120,168},{255,201,146},330,235)->SetCastShadows(false);
    Light({-596,255,270},{255,188,115},2360,780);
    Light({-596,-495,270},{255,194,133},2160,751);
    Light({-837,-76,382},{145,181,218},5750,1140)->SetCastShadows(false);
    Light({-1075,-221,205},{142,185,223},3800,798)->SetCastShadows(false);
    Light({-1075,175,205},{191,202,233},4450,770)->SetCastShadows(false);
    // Broad bounce from the window and work surfaces keeps the shelves legible.
    Light({-194,-114,109},{159,192,209},1180,485)->SetCastShadows(false);
    Light({177,-209,85},{221,180,138},172,159)->SetCastShadows(false);
    Light({102,-184,160},{212,222,221},790,340)->SetCastShadows(false);
    Light({-100,267,189},{217,205,186},390,296)->SetCastShadows(false);
    Light({-7,241,173},{174,191,197},650,355)->SetCastShadows(false);
    Light({42,-24,133},{187,206,214},270,399)->SetCastShadows(false);
    Light({381,-193,186},{158,181,189},385,316)->SetCastShadows(false);
    Light({383,162,210},{163,185,201},450,420);
    Light({505,186,148},{164,191,196},305,331)->SetCastShadows(false);
    Light({427,96,176},{211,209,187},295,228)->SetCastShadows(false);
    Light({390,153,213},{168,191,202},230,227)->SetCastShadows(false);
    Light({542,-147,196},{205,202,165},168,221)->SetCastShadows(false);
    Light({-1265,-422,212},{249,198,130},684,337)->SetCastShadows(false);
    Light({741,-221,237},{244,181,119},1050,520);
    Light({858,-192,205},{158,189,211},460,248)->SetCastShadows(false);
    Light({-152,253,146},{89,193,186},155,145)->SetCastShadows(false);
    for(int i=0;i<3;++i)
        Light({571,75.+125*i,149},i==1?FColor(243,156,66):FColor(68,195,212),154,141)->SetCastShadows(false);
    Lab=Light({522,174,235},{253,112,77},1380,426);
    Lab->SetSourceRadius(34);
    Lab->SetCastShadows(false);
    LabFill=Light({413,144,177},{102,168,217},730,330);
    LabFill->SetCastShadows(false);
    LabFill->SetSpecularScale(.15f);
    LabFill->SetVisibility(false);
    Lab->SetVisibility(false);
    UpdateSymbols();
    if (!GetWorld()->IsGameWorld()) return;
    if (auto* Base=Surface<UMaterialInterface>(TEXT("M_tapeArcade")))
    {
        Tape=UMaterialInstanceDynamic::Create(Base,this);
        Eye->AddOrUpdateBlendable(Tape,1.f);
    }
    StartAmbience();
}
