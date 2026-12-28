using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpaceBattle.EditorTools;

namespace SpaceBattle.Tests
{
    public class VibrationPermissionTests
    {
        [Test]
        public void IsAddedOnceAndKeepsTheRest()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">"
                    + "<uses-permission android:name=\"android.permission.INTERNET\" /><application><activity android:name=\"Main\" /></application></manifest>");
                VibrationPermission.AddTo(path);
                VibrationPermission.AddTo(path);
                string manifest = File.ReadAllText(path);
                Assert.AreEqual(1, Regex.Matches(manifest, "<uses-permission android:name=\"android.permission.VIBRATE\" />").Count, manifest);
                StringAssert.Contains("android.permission.INTERNET", manifest);
                StringAssert.Contains("<activity android:name=\"Main\" />", manifest);
            }
            finally { File.Delete(path); }
        }
    }
}
