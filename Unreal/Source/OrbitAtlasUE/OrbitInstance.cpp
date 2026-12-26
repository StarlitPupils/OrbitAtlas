#include "OrbitInstance.h"
#include "OrbitDesk.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Engine/Engine.h"
#include "Widgets/SWindow.h"

IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl, OrbitAtlasUE, "OrbitAtlasUE");

void UOrbitInstance::OnStart(){
    Super::OnStart();
    if(auto* View=GetGameViewportClient()){
        FString Directory;
        FParse::Value(FCommandLine::Get(),TEXT("AtlasSession="),Directory);
        FPaths::NormalizeDirectoryName(Directory);
        View->bDisableWorldRendering=true;
        auto Desk=SNew(SOrbitDesk).Directory(Directory);
        View->AddViewportWidgetContent(Desk,10);
        if(auto* PC=GetWorld()->GetFirstPlayerController()){
            PC->SetShowMouseCursor(true);
            PC->SetInputMode(FInputModeUIOnly().SetWidgetToFocus(Desk).SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock));
        }
        if(auto Window=View->GetWindow())Window->SetTitle(FText::FromString(TEXT("OrbitAtlas   /   v1.4.0")));
        if(GEngine)GEngine->SetMaxFPS(60);
    }
}
