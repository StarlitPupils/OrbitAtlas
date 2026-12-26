#pragma once
#include "CoreMinimal.h"
#include "Engine/GameInstance.h"
#include "OrbitInstance.generated.h"

UCLASS()
class UOrbitInstance : public UGameInstance {
    GENERATED_BODY()
public:
    virtual void OnStart() override;
};
