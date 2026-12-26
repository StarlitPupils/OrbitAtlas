using UnrealBuildTool;
public class OrbitAtlasUETarget : TargetRules {
    public OrbitAtlasUETarget(TargetInfo target) : base(target) {
        Type = TargetType.Game;
        DefaultBuildSettings = BuildSettingsVersion.V6;
        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_7;
        ExtraModuleNames.Add("OrbitAtlasUE");
    }
}
