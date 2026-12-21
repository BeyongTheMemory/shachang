using UnityEditor;
using UnityEngine;

internal sealed class TroopSheets : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Jieting/Pixel/")) return;
        var sheet=(TextureImporter)assetImporter;
        sheet.alphaIsTransparency=true;
        sheet.textureCompression=TextureImporterCompression.Uncompressed;
        // Reserve full resolution for effects. A 512 sheet still gives each
        // small actor 128 pixels at source, above its typical onscreen height.
        string name=System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if(name.EndsWith("Ranks")) name="QArmy";
        switch(name) {
            case "XiangYuRear": sheet.maxTextureSize=128; break;
            case "YilingEscort": case "BattleFx": sheet.maxTextureSize=2048; break;
            case "Immovable": case "LeadCharge": case "LongRaid": case "TongguanTrench": sheet.maxTextureSize=256; break;
            case "Items": case "OpeningTreasures": case "Marks": case "Dialogs":
            case "QArmy": case "QOutlaws": case "QCardsA": case "QCardsB": case "HuanRear":
                sheet.maxTextureSize=512; break;
            default: sheet.maxTextureSize=1024; break;
        }
        sheet.npotScale=TextureImporterNPOTScale.None;
        sheet.wrapMode=TextureWrapMode.Clamp;
        sheet.mipmapEnabled=false;
        sheet.filterMode=FilterMode.Point;
    }
}
