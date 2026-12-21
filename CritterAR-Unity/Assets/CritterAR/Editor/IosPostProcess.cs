// CritterAR - iOS project tweaks after each export:
//  * links Photos.framework (used by the screenshot plugin)
//  * adds the "Add to Photos" permission text to Info.plist

#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace CritterAR.EditorTools
{
    public static class IosPostProcess
    {
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "Photos.framework", false);
            proj.WriteToFile(projPath);

            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Saves your CritterAR photos to your library.");
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
