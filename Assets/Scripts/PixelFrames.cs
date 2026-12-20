namespace Shachang
{
    internal sealed partial class TroopMesh
    {
        // Pixel bounds in the source PNG, top left inclusive, bottom right exclusive.
        // Normalize each stance at its supporting foot, before Unity's downsampling.
        static Frame Pose(Sheet sheet,int x,int y,int right,int bottom,int pivot,int ground,int height)
        {
            return new Frame(sheet,x,y,right,bottom,pivot,ground,(float)height/(ground-y),1254,1254);
        }

        static Frame Motion(int x,int y,int right,int bottom,int pivot,int ground,int height)
        {
            return new Frame(Sheet.QMotion,x,y,right,bottom,pivot,ground,(float)height/(ground-y),1448,1086);
        }

        static readonly Frame[] army={
            Pose(Sheet.QArmy,59,18,269,279,150,273,111),
            Pose(Sheet.QArmy,341,18,584,290,448,284,110),
            Pose(Sheet.QArmy,647,37,922,282,784,276,104),
            Pose(Sheet.QArmy,956,118,1227,284,1091,278,62),
            Pose(Sheet.QArmy,46,328,278,587,148,581,110),
            Pose(Sheet.QArmy,342,328,604,589,459,583,110),
            Pose(Sheet.QArmy,665,337,923,589,794,583,105),
            Pose(Sheet.QArmy,959,413,1236,585,1097,579,62),
            Pose(Sheet.QArmy,54,628,251,910,138,904,111),
            Pose(Sheet.QArmy,349,627,581,910,451,904,108),
            Pose(Sheet.QArmy,656,628,912,912,770,906,108),
            Pose(Sheet.QArmy,1008,632,1185,909,1096,903,111),
            Pose(Sheet.QArmy,33,945,269,1233,137,1227,113),
            Pose(Sheet.QArmy,327,941,589,1234,444,1228,113),
            Pose(Sheet.QArmy,640,952,922,1235,767,1229,109),
            Pose(Sheet.QArmy,930,1055,1252,1207,1091,1201,65),
        };

        static readonly Frame[] generals={
            Pose(Sheet.QGenerals,41,9,289,302,149,296,151),
            Pose(Sheet.QGenerals,346,9,598,305,456,299,150),
            Pose(Sheet.QGenerals,649,10,930,305,765,299,149),
            Pose(Sheet.QGenerals,950,93,1231,308,1090,302,96),
            Pose(Sheet.QGenerals,39,317,294,615,150,609,151),
            Pose(Sheet.QGenerals,346,320,608,617,461,611,150),
            Pose(Sheet.QGenerals,643,315,934,618,764,612,149),
            Pose(Sheet.QGenerals,956,395,1232,618,1094,612,96),
            Pose(Sheet.QGenerals,28,630,292,929,144,923,151),
            Pose(Sheet.QGenerals,336,630,614,928,459,922,150),
            Pose(Sheet.QGenerals,643,625,936,929,765,923,149),
            Pose(Sheet.QGenerals,959,736,1239,932,1099,926,96),
            Pose(Sheet.QGenerals,36,946,292,1242,148,1236,151),
            Pose(Sheet.QGenerals,335,942,602,1242,452,1236,150),
            Pose(Sheet.QGenerals,638,944,919,1242,754,1236,149),
            Pose(Sheet.QGenerals,955,1033,1234,1242,1094,1236,96),
        };

        static readonly Frame[] commandUnits={
            Pose(Sheet.QCommand,40,20,296,310,152,304,151),
            Pose(Sheet.QCommand,336,17,610,310,457,304,150),
            Pose(Sheet.QCommand,647,24,922,310,760,304,149),
            Pose(Sheet.QCommand,970,110,1221,307,1095,301,96),
            Pose(Sheet.QCommand,62,347,253,608,157,602,122),
            Pose(Sheet.QCommand,371,349,561,609,466,603,124),
            Pose(Sheet.QCommand,651,347,925,613,788,607,119),
            Pose(Sheet.QCommand,960,446,1233,607,1096,601,64),
            Pose(Sheet.QCommand,54,653,275,921,164,915,95),
            Pose(Sheet.QCommand,354,654,576,921,465,915,96),
            Pose(Sheet.QCommand,683,645,882,921,782,915,95),
            Pose(Sheet.QCommand,974,723,1235,915,1104,909,58),
            Pose(Sheet.QCommand,36,1031,279,1226,157,1220,100),
            Pose(Sheet.QCommand,324,1060,600,1223,462,1217,59),
            Pose(Sheet.QCommand,640,950,913,1240,776,1234,155),
            Pose(Sheet.QCommand,959,945,1227,1240,1093,1234,155),
        };

        static readonly Frame[] wild={
            Pose(Sheet.QWild,54,38,290,293,172,287,106),
            Pose(Sheet.QWild,362,37,588,294,475,288,103),
            Pose(Sheet.QWild,661,38,900,291,780,285,105),
            Pose(Sheet.QWild,957,125,1221,292,1089,286,64),
            Pose(Sheet.QWild,29,338,287,606,158,600,145),
            Pose(Sheet.QWild,332,338,587,606,459,600,151),
            Pose(Sheet.QWild,643,339,913,599,778,593,141),
            Pose(Sheet.QWild,952,424,1234,605,1093,599,88),
            Pose(Sheet.QWild,44,667,290,910,167,904,175),
            Pose(Sheet.QWild,360,665,586,913,473,907,169),
            Pose(Sheet.QWild,657,654,909,905,783,899,171),
            Pose(Sheet.QWild,948,746,1238,907,1093,901,96),
            Pose(Sheet.QWild,18,969,298,1227,158,1221,181),
            Pose(Sheet.QWild,331,949,609,1228,470,1222,197),
            Pose(Sheet.QWild,640,970,922,1230,781,1224,176),
            Pose(Sheet.QWild,942,1049,1238,1226,1090,1220,111),
        };

        static readonly Frame[] outlaws={
            Pose(Sheet.QOutlaws,40,34,291,297,165,291,110),
            Pose(Sheet.QOutlaws,348,34,592,302,470,296,108),
            Pose(Sheet.QOutlaws,663,37,883,293,773,287,109),
            Pose(Sheet.QOutlaws,940,134,1226,300,1083,294,65),
            Pose(Sheet.QOutlaws,22,333,306,616,164,610,149),
            Pose(Sheet.QOutlaws,332,323,598,616,465,610,153),
            Pose(Sheet.QOutlaws,630,345,938,612,784,606,143),
            Pose(Sheet.QOutlaws,945,394,1233,616,1089,610,90),
            Pose(Sheet.QOutlaws,40,653,256,910,148,904,112),
            Pose(Sheet.QOutlaws,331,659,606,912,468,906,109),
            Pose(Sheet.QOutlaws,640,653,862,912,751,906,110),
            Pose(Sheet.QOutlaws,945,742,1236,909,1090,903,63),
            Pose(Sheet.QOutlaws,37,957,276,1228,156,1222,112),
            Pose(Sheet.QOutlaws,328,976,626,1228,477,1222,110),
            Pose(Sheet.QOutlaws,653,946,912,1229,782,1223,115),
            Pose(Sheet.QOutlaws,931,1062,1236,1235,1083,1229,67),
        };

        static readonly Frame[] motion={
            Motion(30,23,324,332,198,326,187),
            Motion(394,23,686,337,562,331,185),
            Motion(747,20,1053,308,919,302,179),
            Motion(1122,23,1412,337,1293,331,185),
            Motion(30,385,313,694,183,688,185),
            Motion(381,385,688,687,533,681,179),
            Motion(754,384,1049,687,934,681,181),
            Motion(1135,381,1414,694,1273,688,186),
            Motion(44,745,326,1042,193,1036,180),
            Motion(394,745,683,1064,559,1058,185),
            Motion(766,741,1034,1057,920,1051,188),
            Motion(1110,750,1400,1057,1264,1051,178),
        };

        // Foot pivots in Infantry.png. Only the portrait faces the camera.
        static readonly Frame[] swordsman={
            new Frame(Sheet.Infantry,65,46,483,471,280,465,.41f,1536,1024),
            new Frame(Sheet.Infantry,573,43,976,471,774,465,.41f,1536,1024),
            new Frame(Sheet.Infantry,1082,36,1494,471,1276,465,.41f,1536,1024),
            new Frame(Sheet.Infantry,14,550,490,958,304,950,.41f,1536,1024),
            new Frame(Sheet.Infantry,524,586,1022,958,744,950,.41f,1536,1024),
            new Frame(Sheet.Infantry,1072,566,1516,958,1304,950,.41f,1536,1024)
        };
        public static Frame Swordsman(int pose) => swordsman[pose];

        // Shield.png packs the hero above his two-handed shield bearers. Pose 5 is UI only.
        static readonly Frame[] shieldman={
            new Frame(Sheet.Infantry,94,42,474,474,270,464,.41f,1536,2048),
            new Frame(Sheet.Infantry,598,42,986,478,776,469,.41f,1536,2048),
            new Frame(Sheet.Infantry,1107,42,1491,460,1283,464,.41f,1536,2048),
            new Frame(Sheet.Infantry,77,546,492,980,271,970,.41f,1536,2048),
            new Frame(Sheet.Infantry,531,585,934,978,751,968,.41f,1536,2048),
            new Frame(Sheet.Infantry,1086,559,1491,983,1276,974,.41f,1536,2048)
        };
        public static Frame Shieldman(int pose) => shieldman[pose];

        // Idle, two strides, forward shove, brace and portrait. Anchor each stance at the boots.
        static readonly Frame[] shieldBearer={
            new Frame(Sheet.Infantry,104,1074,408,1499,257,1490,.41f,1536,2048),
            new Frame(Sheet.Infantry,617,1069,920,1502,768,1493,.41f,1536,2048),
            new Frame(Sheet.Infantry,1129,1069,1432,1492,1280,1493,.41f,1536,2048),
            new Frame(Sheet.Infantry,80,1586,422,2007,247,1998,.41f,1536,2048),
            new Frame(Sheet.Infantry,609,1618,927,2008,768,1999,.41f,1536,2048),
            new Frame(Sheet.Infantry,1099,1565,1455,2016,1276,2007,.41f,1536,2048)
        };
        public static Frame ShieldBearer(int pose) => shieldBearer[pose];

        // Rest, nock, draw, release, brace and portrait. Keep both feet fixed through the shot.
        static readonly Frame[] archer={
            new Frame(Sheet.Infantry,113,40,437,483,266,474,.40f,1536,1024),
            new Frame(Sheet.Infantry,605,29,920,483,748,474,.40f,1536,1024),
            new Frame(Sheet.Infantry,1083,0,1462,485,1252,476,.40f,1536,1024),
            new Frame(Sheet.Infantry,95,520,453,998,268,988,.40f,1536,1024),
            new Frame(Sheet.Infantry,588,573,942,998,748,988,.40f,1536,1024),
            new Frame(Sheet.Infantry,1099,552,1439,998,1257,988,.40f,1536,1024)
        };
        public static Frame Archer(int pose) => archer[pose];

        // Clock phases are shared by all encounters, including the return turn.
        static readonly int[] returnRide={8,9,7,9,4,5,6};
        public static Frame Rider(int pose)
        {
            if(pose==19) return riderKeyframes[3];
            if(pose>=12) return motion[returnRide[pose-12]];
            if(pose==11) return motion[10];
            if(pose==10) return motion[11];
            if(pose>=4 && pose<8) return motion[pose-4];
            return riderKeyframes[pose==9?2:pose==8?1:0];
        }

        // Two sets of eight: idle, three gallop phases, thrust, recoil and two return steps.
        // Use the same hoof line for the airborne phase so the horse actually lifts.
        static readonly Frame[] cavalry={
            Pose(Sheet.Squad,73,8,235,299,156,294,100),
            Pose(Sheet.Squad,387,5,548,299,469,294,101),
            Pose(Sheet.Squad,698,4,868,274,786,294,101),
            Pose(Sheet.Squad,1014,7,1176,301,1098,297,101),
            Pose(Sheet.Squad,65,322,273,610,155,605,99),
            Pose(Sheet.Squad,374,322,573,610,469,605,99),
            Pose(Sheet.Squad,687,312,868,614,786,609,102),
            Pose(Sheet.Squad,1004,311,1184,612,1097,607,102),
            Pose(Sheet.Squad,67,642,238,927,156,922,100),
            Pose(Sheet.Squad,380,641,557,927,469,922,101),
            Pose(Sheet.Squad,694,640,870,892,786,922,101),
            Pose(Sheet.Squad,1004,642,1178,929,1098,924,101),
            Pose(Sheet.Squad,55,962,278,1243,155,1238,99),
            Pose(Sheet.Squad,373,955,574,1241,469,1236,102),
            Pose(Sheet.Squad,684,947,868,1243,786,1238,102),
            Pose(Sheet.Squad,998,947,1184,1243,1097,1238,102)
        };
        public static Frame Cavalry(bool elite,int pose) => cavalry[(elite?8:0)+pose];

        static readonly Frame[] yian={
            Pose(Sheet.Yian,48,0,281,311,165,303,154),
            Pose(Sheet.Yian,331,0,618,311,475,302,154),
            Pose(Sheet.Yian,629,0,939,311,793,303,154),
            Pose(Sheet.Yian,985,0,1210,311,1096,302,154),
            Pose(Sheet.Yian,955,952,1244,1246,1098,1230,101),
            Pose(Sheet.Yian,58,626,264,936,157,923,125),
            Pose(Sheet.Yian,341,626,575,936,463,923,125),
            Pose(Sheet.Yian,625,626,943,936,785,923,125),
            Pose(Sheet.Yian,991,626,1201,936,1092,923,125)
        };
        // Hoof/boot baselines measured on the 1254 px source art.
        public static readonly Frame Kobayakawa=Pose(Sheet.Kobayakawa,36,10,1070,1164,645,1154,156);
        public static readonly Frame GoldSamurai=Pose(Sheet.BitiEnemy,674,4,1218,627,939,622,122);
        public static readonly Frame Gunner=Pose(Sheet.BitiEnemy,123,695,602,1233,321,1223,114);
        public static readonly Frame GunnerAim=Pose(Sheet.BitiEnemy,664,730,1160,1233,960,1223,106);

        static readonly Frame[] mobei={
            Pose(Sheet.Mobei,22,0,280,311,155,303,154),
            Pose(Sheet.Mobei,315,0,593,311,475,302,154),
            Pose(Sheet.Mobei,646,0,931,311,788,303,154),
            Pose(Sheet.Mobei,972,0,1213,311,1094,303,154),
            Pose(Sheet.Mobei,944,944,1254,1241,1096,1225,101),
            Pose(Sheet.Mobei,27,625,267,938,154,926,124),
            Pose(Sheet.Mobei,326,625,580,936,467,925,124),
            Pose(Sheet.Mobei,640,625,938,938,785,925,124),
            Pose(Sheet.Mobei,990,625,1200,938,1095,925,124)
        };
        public static Frame SteppeRider(int pose) => mobei[5+pose];
        public static Frame KingReturn => mobei[3];
        public static Frame LiMuReturn => yian[3];
        public static Frame Border(int pose) => yian[5+pose];
        public static Frame MountedEnemy(string name,int pose)
        {
            switch(name) {
                case "崔乾祐":
                    if(pose==1) return Pose(Sheet.Tongguan,414,0,813,433,614,425,161);
                    if(pose==2) return Pose(Sheet.Tongguan,836,22,1254,422,1043,404,144);
                    return Pose(Sheet.Tongguan,34,4,398,432,210,418,155);
                case "也先": return Pose(Sheet.Tumu,841,0,1254,456,1047,450,157);
                case "左贤王": return mobei[pose==3?4:pose];
                case "李牧": return yian[pose==3?4:pose];
                case "赵括": return generals[pose];
                case "张郃": return generals[4+pose];
                case "徐晃": return generals[8+pose];
                case "金兀术": return generals[12+pose];
                case "吕蒙": return commandUnits[pose];
                case "斥候": return commandUnits[8+pose];
                default: return pose==3 ? army[15] : army[8+pose];
            }
        }

        // Animation phases index into a row of resting, moving, attacking and fallen poses.
        static readonly int[] infantryPose={0,1,0,1,2,0}, flankPose={0,1,1,2};
        static readonly int[] mountedPose={0,1,2,1,0,3}, zhaoPose={8,9,8,9,11,10};
        static readonly int[] predatorPose={0,1,0,1,2,2,1,0,3};
        static readonly int[] banditPose={0,1,0,2,2,3,4,5,6,7}, wolfPose={0,1,0,2,0,3,4,5,6,7};
        static readonly int[] thiefPose={8,9,8,9,10,11,10}, routedPose={4,5,5,4,6,6,4,4,7};
        static readonly int[] marauderPose={12,13,12,13,13,14,12,12,15};
        public static Frame Infantry(bool returning,int pose) => army[returning?1:infantryPose[pose]];
        public static Frame Flank(int pose) => army[4+flankPose[pose]];
        public static Frame TigerRider(int pose) => army[12+mountedPose[pose]];
        public static Frame Defeat(string name,int row,int phase) => row==2 ? MountedEnemy(name,phase<2?0:3) :
            army[row*4+(phase<2?0:3)];
        public static Frame Zhao(int pose) => pose<3 ? commandUnits[8+pose] : army[zhaoPose[pose-3]];
        public static Frame Wolf(int pose) => wild[wolfPose[pose]];
        public static Frame Tiger(int pose) => wild[8+predatorPose[pose]];
        public static Frame Bear(int pose) => wild[12+predatorPose[pose]];
        public static Frame Bandit(int pose) => outlaws[banditPose[pose]];
        public static Frame Thief(int pose) => pose>=7 ? commandUnits[pose+5] : outlaws[thiefPose[pose]];
        public static Frame Marauder(int pose) => outlaws[marauderPose[pose]];
        public static Frame Routed(int pose) => commandUnits[routedPose[pose]];
    }
}
