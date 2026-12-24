using System;
using System.IO;
using UnityEditor;
using WeChatWASM;

public static class WeChatBuild
{
    public static void Build() => Export(true);
    public static void Convert() => Export(false);

    static void Export(bool build)
    {
        Prototype.Setup();
        var config = WXConvertCore.config;
        var project = config.ProjectConf;
        project.Appid = "wxdb92a67d61e1da55";
        project.projectName = "无限沙场";
        project.relativeDST = "Export";
        project.DST = Path.GetFullPath(project.relativeDST);
        project.Orientation = 0;
        project.CDN = project.StreamCDN = "http://127.0.0.1:8618";
        project.assetLoadType = 1; // Ship Unity startup data alongside wasmcode, keep StreamingAssets on CDN.
        project.compressDataPackage = true;
        project.MemorySize = 256;
        config.CompileOptions.Webgl2 = true;
        config.CompileOptions.DevelopBuild = false;
        config.CompileOptions.Il2CppOptimizeSize = true;
        // Favor the smaller WASM download over faster parallel compression.
        config.CompileOptions.brotliMT = false;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        var result = WXConvertCore.DoExport(build);
        if (result != WXConvertCore.WXExportError.SUCCEED)
            throw new Exception("WeChat export failed: " + result);
    }
}
