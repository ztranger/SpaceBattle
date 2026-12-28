using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace SpaceBattle.EditorTools
{
    /// <summary>Lets the Android build use the vibration motor. See Haptics.</summary>
    public sealed class VibrationPermission : IPostGenerateGradleAndroidProject
    {
        const string Permission = "android.permission.VIBRATE";
        const string Android = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path) => AddTo(Path.Combine(path, "src", "main", "AndroidManifest.xml"));

        public static void AddTo(string manifestPath)
        {
            var manifest = new XmlDocument();
            manifest.Load(manifestPath);
            foreach (XmlElement used in manifest.GetElementsByTagName("uses-permission"))
                if (used.GetAttribute("name", Android) == Permission) return;
            var permission = manifest.CreateElement("uses-permission");
            permission.SetAttribute("name", Android, Permission);
            manifest.DocumentElement.AppendChild(permission);
            manifest.Save(manifestPath);
        }
    }
}
