using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>Uygulama içi güncelleme için manifest'e kurulum izni ve APK sağlayıcısını ekler.</summary>
public class AndroidManifestPatch : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;
    const string Ns = "http://schemas.android.com/apk/res/android";

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(file)) { UnityEngine.Debug.LogWarning("Manifest bulunamadı: " + file); return; }
        var doc = new XmlDocument();
        doc.Load(file);
        var manifest = doc.DocumentElement;
        if (doc.SelectSingleNode("//uses-permission[@*[local-name()='name']='android.permission.REQUEST_INSTALL_PACKAGES']") == null)
        {
            var perm = doc.CreateElement("uses-permission");
            perm.SetAttribute("name", Ns, "android.permission.REQUEST_INSTALL_PACKAGES");
            manifest.PrependChild(perm);
        }
        var app = manifest.SelectSingleNode("application") as XmlElement;
        if (app == null) { app = doc.CreateElement("application"); manifest.AppendChild(app); }
        if (doc.SelectSingleNode("//provider[@*[local-name()='name']='io.github.umitgoncaacell.holdingsim.ApkProvider']") == null)
        {
            var prov = doc.CreateElement("provider");
            prov.SetAttribute("name", Ns, "io.github.umitgoncaacell.holdingsim.ApkProvider");
            prov.SetAttribute("authorities", Ns, "io.github.umitgoncaacell.holdingsim.apk");
            prov.SetAttribute("exported", Ns, "false");
            prov.SetAttribute("grantUriPermissions", Ns, "true");
            app.AppendChild(prov);
        }
        doc.Save(file);
        UnityEngine.Debug.Log("Manifest güncellendi: kurulum izni ve ApkProvider eklendi");
    }
}
