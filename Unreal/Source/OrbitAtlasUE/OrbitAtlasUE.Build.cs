using UnrealBuildTool;

public class OrbitAtlasUE : ModuleRules {
    public OrbitAtlasUE(ReadOnlyTargetRules target) : base(target) {
        PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
        PublicDependencyModuleNames.AddRange(new[] { "Core", "CoreUObject", "Engine", "InputCore", "Slate", "SlateCore", "Json", "ApplicationCore", "RenderCore", "RHI" });
    }
}
