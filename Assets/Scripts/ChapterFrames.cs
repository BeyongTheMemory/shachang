namespace Shachang
{
    internal sealed partial class TroopMesh
    {
        // Four frames per Yiling rank. Coordinates are actual pixels, boots at y=61.
        static RankArt YilingRank(int row,Frame hit)
        {
            var poses=new Frame[4];
            for(int i=0;i<4;i++)
                poses[i]=new Frame(Sheet.QWild,64*i,64*row,64*i+64,64*row+64,
                    64*i+32,64*row+61,2,256,512);
            return new RankArt("YilingRanks",hit,poses);
        }
        static readonly RankArt wuPursuit=YilingRank(0,HitArt.wuPursuit),wuTorch=YilingRank(1,HitArt.wuTorch),wuBlockade=YilingRank(2,HitArt.wuBlockade),
            wuArcher=YilingRank(3,HitArt.wuArcher),wuSpear=YilingRank(4,HitArt.wuSpear),wuOverseer=YilingRank(5,HitArt.wuOverseer),
            wuAmbusher=YilingRank(6,HitArt.wuAmbusher),luXun=YilingRank(7,HitArt.luXun);

        // Ready, stride, attack, fallen (rear view for Yan and Yanmen cavalry).
        // Coordinates are in source pixels, with a foot or hoof pivot.
        static readonly RankArt riverScout=new RankArt("WujiangRanks",HitArt.riverScout,
            Pose(Sheet.QWild,77,0,245,309,158,300,112),
            Pose(Sheet.QWild,334,0,565,311,467,300,112),
            Pose(Sheet.QWild,626,0,888,308,792,300,112),
            Pose(Sheet.QWild,943,65,1243,291,1092,282,86));
        static readonly RankArt riverBow=new RankArt("WujiangRanks",HitArt.riverBow,
            Pose(Sheet.QWild,75,312,276,619,155,612,114),
            Pose(Sheet.QWild,349,312,580,620,470,608,114),
            Pose(Sheet.QWild,640,314,935,620,782,615,114),
            Pose(Sheet.QWild,941,400,1254,616,1090,603,82));
        static readonly RankArt riverLance=new RankArt("WujiangRanks",HitArt.riverLance,
            Pose(Sheet.QWild,70,625,237,936,156,929,121),
            Pose(Sheet.QWild,331,624,552,938,464,925,121),
            Pose(Sheet.QWild,672,624,927,937,779,929,121),
            Pose(Sheet.QWild,940,722,1247,936,1091,917,89));
        static readonly RankArt riverGeneral=new RankArt("WujiangRanks",HitArt.riverGeneral,
            Pose(Sheet.QWild,28,938,269,1254,157,1248,154),
            Pose(Sheet.QWild,317,939,585,1254,463,1244,154),
            Pose(Sheet.QWild,624,938,937,1254,783,1248,154),
            Pose(Sheet.QWild,938,1044,1246,1253,1095,1226,98));
        // Captured equipment, red headbands. Feet are independent of the
        // drum, hammer and tower shield. Final column holds the fallen poses.
        static readonly RankArt rebelDrum=new RankArt("Rebels",HitArt.rebelDrum,
            Pose(Sheet.QOutlaws,25,14,277,314,158,305,110),
            Pose(Sheet.QOutlaws,335,13,596,317,473,311,110),
            Pose(Sheet.QOutlaws,642,15,905,318,774,308,110),
            Pose(Sheet.QOutlaws,939,115,1250,325,1091,311,73));
        static readonly RankArt rebelMace=new RankArt("Rebels",HitArt.rebelMace,
            Pose(Sheet.QOutlaws,12,328,270,621,158,613,110),
            Pose(Sheet.QOutlaws,334,328,584,623,472,615,110),
            Pose(Sheet.QOutlaws,627,335,945,621,743,612,107),
            Pose(Sheet.QOutlaws,947,414,1250,627,1095,611,71));
        static readonly RankArt rebelHammer=new RankArt("Rebels",HitArt.rebelHammer,
            Pose(Sheet.QOutlaws,10,636,310,936,151,926,154),
            Pose(Sheet.QOutlaws,344,625,615,936,446,926,154),
            Pose(Sheet.QOutlaws,620,646,931,936,740,921,146),
            Pose(Sheet.QOutlaws,931,708,1250,934,1095,913,106));
        static readonly RankArt rebelGuard=new RankArt("Rebels",HitArt.rebelGuard,
            Pose(Sheet.QOutlaws,9,953,294,1241,147,1231,154),
            Pose(Sheet.QOutlaws,321,951,582,1241,449,1231,154),
            Pose(Sheet.QOutlaws,608,954,890,1242,734,1233,154),
            Pose(Sheet.QOutlaws,942,1051,1254,1253,1065,1236,104));

        // The tip of the blade sits above the next pose's loose headband
        // in the same column. Draw the two strips with their own pose pivots.
        static readonly Frame rebelBladeTip=new Frame(Sheet.QOutlaws,890,1048,938,1119,734,1233,154f/(1233-954),1254,1254);
        static readonly Frame rebelCloth=new Frame(Sheet.QOutlaws,893,1131,942,1234,1065,1236,104f/(1236-1051),1254,1254);

        static readonly RankArt zhaoScout=new RankArt("ZhaoRanks",HitArt.zhaoScout,
            Pose(Sheet.QWild,45,22,263,291,163,286,84),
            Pose(Sheet.QWild,350,22,579,300,471,295,84),
            Pose(Sheet.QWild,660,35,919,292,770,287,80),
            Pose(Sheet.QWild,957,122,1237,292,1097,287,53));
        static readonly RankArt rampart=new RankArt("ZhaoRanks",HitArt.rampart,
            Pose(Sheet.QWild,50,322,270,598,172,593,109),
            Pose(Sheet.QWild,350,324,581,607,477,602,109),
            Pose(Sheet.QWild,655,334,921,607,753,602,105),
            Pose(Sheet.QWild,957,407,1237,591,1097,586,72));
        static readonly RankArt zhaoBow=new RankArt("ZhaoRanks",HitArt.zhaoBow,
            Pose(Sheet.QWild,37,642,260,898,153,893,108),
            Pose(Sheet.QWild,350,642,567,906,457,901,108),
            Pose(Sheet.QWild,644,651,918,908,768,903,104),
            Pose(Sheet.QWild,957,704,1232,884,1095,879,75));
        static readonly RankArt warden=new RankArt("ZhaoRanks",HitArt.warden,
            Pose(Sheet.QWild,26,944,295,1231,143,1226,146),
            Pose(Sheet.QWild,325,942,604,1235,444,1230,146),
            Pose(Sheet.QWild,623,947,928,1239,764,1234,142),
            Pose(Sheet.QWild,928,1047,1241,1223,1083,1218,89));
        static readonly RankArt zhaoAmbush=new RankArt("YanmenRanks",HitArt.zhaoAmbush,
            Pose(Sheet.QWild,49,35,257,284,158,279,104),
            Pose(Sheet.QWild,341,27,589,289,464,284,104),
            Pose(Sheet.QWild,650,43,925,285,765,280,100),
            Pose(Sheet.QWild,964,118,1229,289,1097,284,71));
        static readonly RankArt frontier=new RankArt("YanmenRanks",HitArt.frontier,
            Pose(Sheet.QWild,29,326,273,595,165,590,108),
            Pose(Sheet.QWild,343,325,585,604,475,599,108),
            Pose(Sheet.QWild,657,333,931,601,758,596,104),
            Pose(Sheet.QWild,947,398,1233,596,1090,591,79));
        static readonly RankArt yanmen=new RankArt("YanmenRanks",HitArt.yanmen,
            Pose(Sheet.QWild,43,639,250,918,153,913,112),
            Pose(Sheet.QWild,338,638,562,926,465,921,112),
            Pose(Sheet.QWild,645,639,928,926,773,921,108),
            Pose(Sheet.QWild,985,645,1184,918,1085,913,110));
        static readonly RankArt yanmenChief=new RankArt("YanmenRanks",HitArt.yanmenChief,
            Pose(Sheet.QWild,23,951,262,1238,147,1233,150),
            Pose(Sheet.QWild,332,952,581,1241,461,1236,150),
            Pose(Sheet.QWild,631,952,921,1241,780,1236,146),
            Pose(Sheet.QWild,940,1055,1238,1226,1089,1221,89));
        static readonly RankArt nomad=new RankArt("SteppeRanks",HitArt.nomad,
            Pose(Sheet.QWild,62,3,265,291,161,286,111),
            Pose(Sheet.QWild,355,9,574,295,461,290,111),
            Pose(Sheet.QWild,648,19,909,295,758,290,107),
            Pose(Sheet.QWild,968,114,1218,291,1093,286,68));
        static readonly RankArt horseBow=new RankArt("SteppeRanks",HitArt.horseBow,
            Pose(Sheet.QWild,47,316,260,608,161,603,111),
            Pose(Sheet.QWild,361,319,568,614,460,609,111),
            Pose(Sheet.QWild,658,319,899,614,768,609,107),
            Pose(Sheet.QWild,968,398,1218,604,1093,599,78));
        static readonly RankArt bodyguard=new RankArt("SteppeRanks",HitArt.bodyguard,
            Pose(Sheet.QWild,63,626,254,921,158,916,112),
            Pose(Sheet.QWild,347,632,571,924,455,919,112),
            Pose(Sheet.QWild,648,634,925,924,760,919,108),
            Pose(Sheet.QWild,949,711,1223,909,1086,904,75));
        static readonly RankArt chieftain=new RankArt("SteppeRanks",HitArt.chieftain,
            Pose(Sheet.QWild,36,941,256,1235,149,1230,149),
            Pose(Sheet.QWild,328,941,572,1244,451,1239,149),
            Pose(Sheet.QWild,612,948,910,1244,746,1239,145),
            Pose(Sheet.QWild,927,1048,1241,1229,1084,1224,91));
        static readonly RankArt caoVanguard=new RankArt("CaoRanks",HitArt.caoVanguard,
            Pose(Sheet.QWild,59,19,268,282,165,277,106),
            Pose(Sheet.QWild,348,19,579,292,475,287,106),
            Pose(Sheet.QWild,653,37,912,288,757,283,102),
            Pose(Sheet.QWild,954,121,1225,292,1090,287,68));
        static readonly RankArt caoShield=new RankArt("CaoRanks",HitArt.caoShield,
            Pose(Sheet.QWild,51,331,273,599,169,594,109),
            Pose(Sheet.QWild,340,328,580,609,486,604,109),
            Pose(Sheet.QWild,646,336,911,606,747,601,105),
            Pose(Sheet.QWild,955,413,1237,596,1096,591,74));
        static readonly RankArt caoPike=new RankArt("CaoRanks",HitArt.caoPike,
            Pose(Sheet.QWild,54,634,256,899,151,894,108),
            Pose(Sheet.QWild,352,645,587,899,463,894,108),
            Pose(Sheet.QWild,651,648,912,902,764,897,104),
            Pose(Sheet.QWild,950,689,1241,877,1096,872,76));
        static readonly RankArt caoCaptain=new RankArt("CaoRanks",HitArt.caoCaptain,
            Pose(Sheet.QWild,28,933,287,1236,149,1231,149),
            Pose(Sheet.QWild,333,931,593,1240,461,1235,149),
            Pose(Sheet.QWild,633,930,922,1240,771,1235,145),
            Pose(Sheet.QWild,931,1042,1249,1216,1090,1211,85));
        static readonly RankArt navy=new RankArt("WuRanks",HitArt.navy,
            Pose(Sheet.QWild,24,29,258,300,137,295,106),
            Pose(Sheet.QWild,345,30,583,304,447,299,106),
            Pose(Sheet.QWild,639,38,930,301,760,296,102),
            Pose(Sheet.QWild,955,114,1234,301,1095,296,73));
        static readonly RankArt boatman=new RankArt("WuRanks",HitArt.boatman,
            Pose(Sheet.QWild,38,339,238,604,138,599,106),
            Pose(Sheet.QWild,344,336,559,604,441,599,106),
            Pose(Sheet.QWild,646,348,891,607,769,602,102),
            Pose(Sheet.QWild,942,416,1229,591,1086,586,69));
        static readonly RankArt sailor=new RankArt("WuRanks",HitArt.sailor,
            Pose(Sheet.QWild,19,641,258,919,136,914,108),
            Pose(Sheet.QWild,331,640,570,920,449,915,108),
            Pose(Sheet.QWild,633,642,923,919,758,914,104),
            Pose(Sheet.QWild,938,712,1244,901,1091,896,73));
        static readonly RankArt wuCaptain=new RankArt("WuRanks",HitArt.wuCaptain,
            Pose(Sheet.QWild,14,947,264,1232,132,1227,144),
            Pose(Sheet.QWild,313,947,577,1233,439,1228,144),
            Pose(Sheet.QWild,617,955,924,1234,748,1229,140),
            Pose(Sheet.QWild,924,1036,1246,1221,1082,1216,93));
        static readonly RankArt weiScout=new RankArt("WeiRanks",HitArt.weiScout,
            Pose(Sheet.QWild,57,27,285,286,153,281,102),
            Pose(Sheet.QWild,345,27,569,291,466,286,102),
            Pose(Sheet.QWild,652,34,914,286,775,281,98),
            Pose(Sheet.QWild,958,114,1224,286,1091,281,67));
        static readonly RankArt supplies=new RankArt("WeiRanks",HitArt.supplies,
            Pose(Sheet.QWild,31,329,279,593,147,588,105),
            Pose(Sheet.QWild,345,326,586,600,465,595,105),
            Pose(Sheet.QWild,649,339,914,596,774,591,101),
            Pose(Sheet.QWild,938,412,1230,595,1084,590,72));
        static readonly RankArt weiShield=new RankArt("WeiRanks",HitArt.weiShield,
            Pose(Sheet.QWild,48,633,272,903,169,898,108),
            Pose(Sheet.QWild,355,631,573,907,455,902,108),
            Pose(Sheet.QWild,655,638,931,907,764,902,104),
            Pose(Sheet.QWild,956,678,1234,879,1095,874,80));
        static readonly RankArt weiCaptain=new RankArt("WeiRanks",HitArt.weiCaptain,
            Pose(Sheet.QWild,30,942,280,1238,152,1233,149),
            Pose(Sheet.QWild,328,946,586,1241,452,1236,149),
            Pose(Sheet.QWild,618,953,914,1241,756,1236,145),
            Pose(Sheet.QWild,913,1059,1237,1211,1075,1206,76));
        static readonly RankArt decoy=new RankArt("YanRanks",HitArt.decoy,
            Pose(Sheet.QWild,54,34,249,282,152,277,103),
            Pose(Sheet.QWild,350,34,561,288,466,283,103),
            Pose(Sheet.QWild,649,50,909,287,760,282,99),
            Pose(Sheet.QWild,949,132,1221,287,1085,282,64));
        static readonly RankArt mountain=new RankArt("YanRanks",HitArt.mountain,
            Pose(Sheet.QWild,28,335,279,579,150,574,105),
            Pose(Sheet.QWild,330,335,582,581,446,576,105),
            Pose(Sheet.QWild,639,346,902,582,767,577,101),
            Pose(Sheet.QWild,934,412,1223,589,1079,584,76));
        // River archers share a formation with the WuRanks atlas in QWild.
        static readonly RankArt riverArcher=new RankArt("YanRanks",HitArt.riverArcher,
            Pose(Sheet.QOutlaws,28,335,279,579,150,574,105),
            Pose(Sheet.QOutlaws,330,335,582,581,446,576,105),
            Pose(Sheet.QOutlaws,639,346,902,582,767,577,101),
            Pose(Sheet.QOutlaws,934,412,1223,589,1079,584,76));
        static readonly RankArt yanRider=new RankArt("YanRanks",HitArt.yanRider,
            Pose(Sheet.QWild,43,616,247,894,156,889,112),
            Pose(Sheet.QWild,351,617,562,901,465,896,112),
            Pose(Sheet.QWild,647,619,903,901,768,896,108),
            Pose(Sheet.QWild,999,623,1181,897,1090,892,110));
        static readonly RankArt yanChief=new RankArt("YanRanks",HitArt.yanChief,
            Pose(Sheet.QWild,25,917,272,1235,149,1230,149),
            Pose(Sheet.QWild,326,917,579,1238,453,1233,149),
            Pose(Sheet.QWild,626,924,918,1240,760,1235,145),
            Pose(Sheet.QWild,918,1026,1246,1231,1080,1226,95));
        static readonly RankArt jurchen=new RankArt("JinRanks",HitArt.jurchen,
            Pose(Sheet.QWild,55,15,257,284,159,279,107),
            Pose(Sheet.QWild,357,15,563,287,459,282,107),
            Pose(Sheet.QWild,658,22,901,284,764,279,103),
            Pose(Sheet.QWild,960,109,1227,287,1094,282,70));
        static readonly RankArt pagoda=new RankArt("JinRanks",HitArt.pagoda,
            Pose(Sheet.QWild,56,308,252,601,152,596,114),
            Pose(Sheet.QWild,353,304,560,601,451,596,114),
            Pose(Sheet.QWild,653,312,908,601,745,596,110),
            Pose(Sheet.QWild,953,374,1221,608,1087,603,91));
        static readonly RankArt hookRider=new RankArt("JinRanks",HitArt.hookRider,
            Pose(Sheet.QWild,61,624,254,913,157,908,112),
            Pose(Sheet.QWild,354,624,551,913,459,908,112),
            Pose(Sheet.QWild,651,630,909,913,754,908,108),
            Pose(Sheet.QWild,950,710,1223,895,1087,890,71));
        static readonly RankArt jinChief=new RankArt("JinRanks",HitArt.jinChief,
            Pose(Sheet.QWild,14,932,289,1237,149,1232,149),
            Pose(Sheet.QWild,315,932,588,1238,451,1233,149),
            Pose(Sheet.QWild,621,933,922,1238,756,1233,145),
            Pose(Sheet.QWild,922,1043,1242,1230,1082,1225,91));
        static readonly RankArt raider=new RankArt("OiratRanks",HitArt.raider,
            Pose(Sheet.QWild,42,4,280,303,161,298,110),
            Pose(Sheet.QWild,349,4,592,306,469,301,110),
            Pose(Sheet.QWild,656,4,929,309,748,304,106),
            Pose(Sheet.QWild,953,124,1226,300,1090,295,64));
        static readonly RankArt skirmisher=new RankArt("OiratRanks",HitArt.skirmisher,
            Pose(Sheet.QWild,55,318,277,603,172,598,107),
            Pose(Sheet.QWild,352,318,579,607,465,602,107),
            Pose(Sheet.QWild,661,322,927,613,760,608,103),
            Pose(Sheet.QWild,951,404,1229,603,1090,598,74));
        static readonly RankArt hunter=new RankArt("OiratRanks",HitArt.hunter,
            Pose(Sheet.QWild,48,618,268,909,158,904,111),
            Pose(Sheet.QWild,357,619,573,910,462,905,111),
            Pose(Sheet.QWild,649,629,926,910,753,905,107),
            Pose(Sheet.QWild,951,716,1232,905,1092,900,72));
        static readonly RankArt oiratChief=new RankArt("OiratRanks",HitArt.oiratChief,
            Pose(Sheet.QWild,30,917,275,1239,154,1234,149),
            Pose(Sheet.QWild,327,917,577,1243,467,1238,149),
            Pose(Sheet.QWild,633,921,913,1243,765,1238,145),
            Pose(Sheet.QWild,930,1021,1248,1215,1089,1210,89));
        static readonly RankArt ashigaru=new RankArt("BitiRanks",HitArt.ashigaru,
            Pose(Sheet.QWild,70,48,251,291,150,286,108),
            Pose(Sheet.QWild,372,48,576,291,458,286,108),
            Pose(Sheet.QWild,650,61,923,289,763,284,104),
            Pose(Sheet.QWild,947,132,1224,288,1086,283,69));
        static readonly RankArt matchlock=new RankArt("BitiRanks",HitArt.matchlock,
            Pose(Sheet.QWild,66,347,271,601,148,596,103),
            Pose(Sheet.QWild,367,347,588,605,459,600,103),
            Pose(Sheet.QWild,664,362,911,600,753,595,99),
            Pose(Sheet.QWild,939,426,1229,582,1084,577,63));
        static readonly RankArt retainer=new RankArt("BitiRanks",HitArt.retainer,
            Pose(Sheet.QWild,66,645,270,911,153,906,112),
            Pose(Sheet.QWild,357,648,577,912,464,907,112),
            Pose(Sheet.QWild,658,652,908,911,759,906,108),
            Pose(Sheet.QWild,939,702,1232,880,1086,875,74));
        static readonly RankArt daimyo=new RankArt("BitiRanks",HitArt.daimyo,
            Pose(Sheet.QWild,32,954,265,1227,143,1222,149),
            Pose(Sheet.QWild,327,948,575,1236,453,1231,149),
            Pose(Sheet.QWild,620,959,916,1229,755,1224,145),
            Pose(Sheet.QWild,927,1034,1235,1220,1081,1215,101));
        static readonly RankArt zhaoCharge=new RankArt("CavalryRanks",HitArt.zhaoCharge,
            Pose(Sheet.QOutlaws,61,4,263,304,162,299,102),
            Pose(Sheet.QOutlaws,360,5,575,306,471,301,102),
            Pose(Sheet.QOutlaws,661,12,925,306,767,301,98),
            Pose(Sheet.QOutlaws,975,130,1230,298,1103,293,57));
        static readonly RankArt border=new RankArt("CavalryRanks",HitArt.border,
            Pose(Sheet.QOutlaws,56,314,256,617,163,612,110),
            Pose(Sheet.QOutlaws,351,322,573,620,467,615,110),
            Pose(Sheet.QOutlaws,651,325,911,620,770,615,106),
            Pose(Sheet.QOutlaws,971,433,1231,599,1101,594,60));
        static readonly RankArt tigerGuard=new RankArt("CavalryRanks",HitArt.tigerGuard,
            Pose(Sheet.QOutlaws,56,635,265,925,164,920,113),
            Pose(Sheet.QOutlaws,349,638,570,923,467,918,113),
            Pose(Sheet.QOutlaws,647,642,925,926,768,921,109),
            Pose(Sheet.QOutlaws,966,750,1231,896,1099,891,56));
        static readonly RankArt jinRider=new RankArt("CavalryRanks",HitArt.jinRider,
            Pose(Sheet.QOutlaws,61,943,264,1245,158,1240,110),
            Pose(Sheet.QOutlaws,359,944,579,1248,464,1243,110),
            Pose(Sheet.QOutlaws,652,948,912,1249,763,1244,106),
            Pose(Sheet.QOutlaws,956,1071,1231,1232,1094,1227,58));
        static readonly RankArt oirat=new RankArt("GuardRanks",HitArt.oirat,
            Pose(Sheet.QOutlaws,60,6,262,301,159,296,111),
            Pose(Sheet.QOutlaws,345,2,568,307,464,302,111),
            Pose(Sheet.QOutlaws,651,10,915,307,766,302,107),
            Pose(Sheet.QOutlaws,957,119,1222,287,1090,282,63));
        static readonly RankArt yanDecoy=new RankArt("GuardRanks",HitArt.yanDecoy,
            Pose(Sheet.QOutlaws,43,328,285,603,146,598,104),
            Pose(Sheet.QOutlaws,336,331,589,607,459,602,104),
            Pose(Sheet.QOutlaws,642,337,905,607,749,602,100),
            Pose(Sheet.QOutlaws,957,377,1234,597,1096,592,83));
        static readonly RankArt redGunner=new RankArt("GuardRanks",HitArt.redGunner,
            Pose(Sheet.QOutlaws,66,633,274,916,154,911,104),
            Pose(Sheet.QOutlaws,367,635,579,916,451,911,104),
            Pose(Sheet.QOutlaws,669,637,909,916,780,911,100),
            Pose(Sheet.QOutlaws,957,716,1232,898,1095,893,66));
        static readonly RankArt outrider=new RankArt("GuardRanks",HitArt.outrider,
            Pose(Sheet.QOutlaws,41,941,268,1245,156,1240,111),
            Pose(Sheet.QOutlaws,339,941,583,1244,463,1239,111),
            Pose(Sheet.QOutlaws,642,943,911,1244,762,1239,107),
            Pose(Sheet.QOutlaws,949,1066,1235,1233,1092,1228,60));
    }
}
