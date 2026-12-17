using UnityEditor;

// Each sprite is displayed at only a fraction of the original artwork's size.
internal sealed class TroopSheets : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        switch(assetPath) {
            case "Assets/Resources/Jieting/Piles.png":
            case "Assets/Resources/Jieting/Kits.png":
            case "Assets/Resources/Jieting/Treasures.png":
            case "Assets/Resources/Jieting/Status.png":
            case "Assets/Resources/Jieting/Defeat.png":
            case "Assets/Resources/Jieting/Commanders.png":
            case "Assets/Resources/Jieting/Vanguard.png":
            case "Assets/Resources/Jieting/Return.png":
            case "Assets/Resources/Jieting/Riders.png":
            case "Assets/Resources/Jieting/CavalryCards.png":
            case "Assets/Resources/Jieting/GuardCard.png":
            case "Assets/Resources/Jieting/Flanks.png":
                var settings=(TextureImporter)assetImporter;
                settings.alphaIsTransparency=true;
                settings.maxTextureSize=(assetPath.EndsWith("/Status.png") || assetPath.EndsWith("/Piles.png") ||
                    assetPath.EndsWith("/GuardCard.png")) ? 256 :
                    (assetPath.EndsWith("/Treasures.png") || assetPath.EndsWith("/Kits.png")) ? 512 : 1024;
                settings.npotScale=TextureImporterNPOTScale.None;
                settings.wrapMode=UnityEngine.TextureWrapMode.Clamp;
                settings.mipmapEnabled=true;
                settings.filterMode=UnityEngine.FilterMode.Trilinear;
                break;
        }
    }
}
