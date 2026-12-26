#include "OrbitInstance.h"
#include "OrbitDesk.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Engine/Engine.h"
#include "Widgets/SWindow.h"
#include "Containers/Ticker.h"

IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl, OrbitAtlasUE, "OrbitAtlasUE");

void UOrbitInstance::OnStart(){
    Super::OnStart();
    if(auto* View=GetGameViewportClient()){
        FString Directory;
        FParse::Value(FCommandLine::Get(),TEXT("AtlasSession="),Directory);
        FPaths::NormalizeDirectoryName(Directory);
        // A hidden/minimized viewport stops ticking Slate. Keep the process
        // lifetime tied to its owner on the engine ticker, even in the tray.
        if(!Directory.IsEmpty()){
            uint32 ParentPID=0;
            FParse::Value(FCommandLine::Get(),TEXT("AtlasOwner="),ParentPID);
            FTSTicker::GetCoreTicker().AddTicker(FTickerDelegate::CreateLambda([Directory,ParentPID](float){
                if(!FPaths::FileExists(Directory/TEXT("atlas.json"))||FPaths::FileExists(Directory/TEXT("quit"))||
                    (ParentPID&&!FPlatformProcess::IsApplicationRunning(ParentPID))){
                    FPlatformMisc::RequestExit(false);
                    return false;
                }
                return true;
            }),.4f);
        }
        View->bDisableWorldRendering=true;
        auto Desk=SNew(SOrbitDesk).Directory(Directory);
        View->AddViewportWidgetContent(Desk,10);
        if(auto* PC=GetWorld()->GetFirstPlayerController()){
            PC->SetShowMouseCursor(true);
            PC->SetInputMode(FInputModeUIOnly().SetWidgetToFocus(Desk).SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock));
        }
        if(auto Window=View->GetWindow()){
            Window->SetTitle(FText::FromString(TEXT("OrbitAtlas   /   v1.4.1")));
            if(!Directory.IsEmpty()){
                TWeakPtr<SOrbitDesk> weak=Desk;
                Window->SetRequestDestroyWindowOverride(FRequestDestroyWindowOverride::CreateLambda([weak](const TSharedRef<SWindow>&){
                    if(auto surface=weak.Pin())surface->RequestClose();else FPlatformMisc::RequestExit(false);
                }));
            }
        }
        if(GEngine)GEngine->SetMaxFPS(60);
    }
}
