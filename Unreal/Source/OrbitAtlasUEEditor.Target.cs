using UnrealBuildTool;
public class OrbitAtlasUEEditorTarget : TargetRules {
    public OrbitAtlasUEEditorTarget(TargetInfo target) : base(target) {
        Type = TargetType.Editor;
        DefaultBuildSettings = BuildSettingsVersion.V6;
        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_7;
        ExtraModuleNames.Add("OrbitAtlasUE");
    }
}
