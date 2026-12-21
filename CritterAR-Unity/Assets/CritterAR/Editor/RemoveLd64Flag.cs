// CritterAR - Xcode 26 workaround (same as Beirut AR).
// The ARKit XR plug-in adds the "-ld64" linker flag, which crashes Xcode 26 with:
//   Assertion failed: (it != _dylibToOrdinal.end()), function dylibToOrdinal
// This strips it from every target after each iOS export. Remove once Unity ships a fixed ARKit package.

#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace CritterAR.EditorTools
{
    public static class RemoveLd64Flag
    {
        [PostProcessBuild(999)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            foreach (var t in new[] { proj.GetUnityMainTargetGuid(), proj.GetUnityFrameworkTargetGuid(), proj.ProjectGuid() })
                proj.UpdateBuildProperty(t, "OTHER_LDFLAGS", new string[0], new[] { "-ld64", "-ld_classic" });
            proj.WriteToFile(projPath);
            UnityEngine.Debug.Log("[CritterAR] Removed -ld64 linker flag for Xcode 26.");
        }
    }
}
#endif
