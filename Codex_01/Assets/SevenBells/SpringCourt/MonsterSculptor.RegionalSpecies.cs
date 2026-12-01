using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            public static bool Build(B mesh,int species,out Matrix4x4 fromStudio)
            {
                fromStudio=Matrix4x4.identity;
                if(species<5 || species>=100)return false;
                Ico();
                var animal=new Creature(mesh,species);
                if(species<30)animal.KilnToRoots(species);
                else if(species<55)animal.ClockToHarbour(species);
                else if(species<80)animal.GlasshouseToOrchard(species);
                else animal.WindmillToObservatory(species);
                fromStudio=animal.FitToCell()*animal.studioPose;
                return true;
            }

            void Paint(int coat,int underside,int marking,int detail)
            {
                skin=coat; belly=underside; accent=marking; trim=detail;
            }

            void KilnToRoots(int species)
            {
                switch(species)
                {
                    case 5: // 숯밤벌레
                    {
                        Paint(0x513B3E, 0xE1AA56, 0xE4552D, 0x332D37);
                        Insect(Bug.Pillbug);
                        Shingles(.39f,-.20f,4,accent,trim);
                        for(int i=-1;i<=1;i++) Gem(V(i*.071f,.40f,.045f),V(i*.098f,.52f,.085f),.038f,0xFF973D);
                        break;
                    }
                    case 6: // 부싯깃새
                    {
                        Paint(0x983A38, 0xFCE2A1, 0xE95132, 0xF8B943);
                        Avian(Bird.Crow);
                        Crest(.62f,-.18f,accent);
                        Leaf(V(0,.46f,.16f),V(0,.61f,.56f),V(.088f,0,0),.033f,0xE5752D);
                        break;
                    }
                    case 7: // 풀무나방
                    {
                        Paint(0x75546A, 0xF0D6B3, 0xE9A648, 0x54405C);
                        Butterfly();
                        Oval(0,.40f,.025f,.139f,.117f,.185f,belly);
                        for(int j=0;j<4;j++) Disc(V(0,.394f,.057f+j*.046f),Vector3.forward,.111f-j*.012f,.023f,trim,accent);
                        break;
                    }
                    case 8: // 가마등도마뱀
                    {
                        EmberNewt();
                        break;
                    }
                    case 9: // 재먹보산양
                    {
                        Paint(0x913F37, 0xECD7A7, 0xE65E30, 0x4F4054);
                        Beast(Mammal.Ram);
                        Crest(.72f,-.23f,belly);
                        foreach(int s in Sides) Flame(V(s*.17f,.58f,-.11f),.14f);
                        break;
                    }
                    case 10: // 먹물문어
                    {
                        Paint(0x71589A, 0xF1DEBA, 0xA993C4, 0x383451);
                        Tentacles(false);
                        for(int i=-1;i<=1;i++) Oval(i*.075f,.493f,-.116f,.040f,.018f,.043f,trim,18);
                        break;
                    }
                    case 11: // 낫달가오리
                    {
                        Paint(0x50447B, 0xE9D5AE, 0x9580B3, 0xD9B56A);
                        Sea(Marine.Ray);
                        foreach(int s in Sides) Crescent(V(s*.28f,.45f,.04f),.082f,trim);
                        break;
                    }
                    case 12: // 등불누에
                    {
                        Paint(0xCBA5BD, 0xF4DDB9, 0x866BA6, 0x523D68);
                        Insect(Bug.Grub);
                        Lantern(V(0,.43f,.22f),.078f,0xFFD98D);
                        break;
                    }
                    case 13: // 탈껍질거미
                    {
                        MoonStiltSpider();
                        break;
                    }
                    case 14: // 그믐아귀
                    {
                        Paint(0x584A88, 0xE1C9D6, 0xA68AC4, 0xEFB454);
                        Sea(Marine.Angler);
                        foreach(int s in Sides) Leaf(V(s*.19f,.37f,.10f),V(s*.28f,.53f,.22f),V(0,.012f,.085f),.034f,accent);
                        break;
                    }
                    case 15: // 항아리쥐며느리
                    {
                        Paint(0xC2613C, 0xF7D68C, 0xE5AA53, 0x654A42);
                        Insect(Bug.Pillbug);
                        for(int j=0;j<3;j++) Hoop(V(0,.26f,-.07f+j*.125f),V(.159f,0,0),V(0,.176f,0),.021f,belly,4,176);
                        break;
                    }
                    case 16: // 돛날개도마뱀
                    {
                        Paint(0xE58A42, 0xF6CF78, 0xF8BB67, 0x45AAA0);
                        Reptilian(Reptile.Lizard);
                        foreach(int s in Sides) Membrane(s,.33f,.51f,accent,trim);
                        break;
                    }
                    case 17: // 바람구멍돌
                    {
                        Paint(0xD19D5F, 0xFBE3A6, 0xB67F42, 0x624838);
                        Bulb(true);
                        for(int j=-1;j<=1;j++) Oval(j*.112f,.43f+(j==0?.053f:0),-.136f,.046f,.022f,.04f,trim,34);
                        Hoop(V(.13f,.18f,.12f),V(.12f,0,0),V(0,.083f,0),.019f,accent,-80,215);
                        break;
                    }
                    case 18: // 톱등땅상어
                    {
                        DuneSawfish();
                        break;
                    }
                    case 19: // 혹주머니낙타
                    {
                        Paint(0xD68F49, 0xFFE1A1, 0xA56A38, 0x426F6A);
                        Beast(Mammal.Camel);
                        Saddle(.70f,.08f);
                        foreach(int s in Sides) Oval(s*.245f,.56f,.085f,.085f,.134f,.116f,trim);
                        break;
                    }
                    case 20: // 눈뭉치담비
                    {
                        Paint(0xBED9EC, 0xF2EBD7, 0x91BCCF, 0x586795);
                        Beast(Mammal.Weasel);
                        Oval(.09f,.70f,.53f,.151f,.138f,.146f,belly);
                        for(int j=-1;j<=1;j++) Oval(j*.084f,.47f,-.06f,.059f,.047f,.055f,belly);
                        break;
                    }
                    case 21: // 얼음부리제비
                    {
                        Paint(0x476EA0, 0xE6E7CF, 0x91CAE4, 0xF4CE75);
                        Avian(Bird.Swallow);
                        Gem(V(0,.51f,-.30f),V(0,.48f,-.52f),.043f,accent);
                        break;
                    }
                    case 22: // 고드름소라
                    {
                        Paint(0x697BAF, 0xE6E8EE, 0x9CCBE1, 0xEDDFAF);
                        Conch();
                        Gem(V(0,.54f,.22f),V(0,.76f,.36f),.062f,accent);
                        break;
                    }
                    case 23: // 설벽멧돼지
                    {
                        GlacierBoar();
                        break;
                    }
                    case 24: // 빙하바다표범
                    {
                        Paint(0x84A5C9, 0xF6F2DF, 0xB8D4DA, 0x6679A7);
                        Sea(Marine.Seal);
                        Shingles(.445f,-.01f,3,belly,accent);
                        break;
                    }
                    case 25: // 씨앗뿔풍뎅이
                    {
                        Paint(0xAE4538, 0xDDC77A, 0xC9543D, 0x77743A);
                        Insect(Bug.Beetle);
                        Horn(V(0,.30f,-.30f),V(0,.40f,-.35f),V(0,.47f,-.29f),.054f,trim);
                        break;
                    }
                    case 26: // 깃잎박각시
                    {
                        Paint(0x7B8742, 0xE9D092, 0xA7AC50, 0x886746);
                        Butterfly();
                        Leaves(.47f,-.14f,2,accent);
                        break;
                    }
                    case 27: // 매듭뿌리구근
                    {
                        Paint(0x916241, 0xD5A567, 0x84A347, 0x5F663B);
                        Bulb();
                        for(int j=0;j<3;j++) Hoop(V(0,.31f+j*.056f,0),V(.20f,0,.015f),V(.028f,.035f,.19f),.037f,skin);
                        Leaves(.53f,0,3,accent);
                        break;
                    }
                    case 28: // 종등거북
                    {
                        AbbeyTortoise();
                        break;
                    }
                    case 29: // 고목뿔사슴
                    {
                        Paint(0x925041, 0xE3C789, 0x8B9A47, 0x745832);
                        Beast(Mammal.Deer);
                        Leaves(.65f,.05f,6,accent);
                        foreach(int s in Sides) Leaf(V(s*.18f,1.14f,-.18f),V(s*.37f,1.21f,-.10f),V(.027f,.036f,0),.020f,accent);
                        break;
                    }
                }
            }

            void ClockToHarbour(int species)
            {
                switch(species)
                {
                    case 30: // 열쇠생쥐
                    {
                        Paint(0xCD874F, 0xF8D99D, 0xA35F44, 0xEBB650);
                        Beast(Mammal.Mouse);
                        Stem(V(.12f,.52f,.49f),V(.13f,.73f,.47f),.028f,trim);
                        foreach(int s in Sides) Hoop(V(.12f+s*.054f,.75f,.47f),V(.056f,0,0),V(0,.052f,0),.019f,trim);
                        break;
                    }
                    case 31: // 진자벌새
                    {
                        Paint(0x378D83, 0xF2C47D, 0xE59551, 0xE0B04B);
                        Avian(Bird.Hummer);
                        Stem(V(0,.34f,-.15f),V(0,.195f,-.17f),.012f,trim);
                        Disc(V(0,.17f,-.17f),Vector3.forward,.064f,.042f,trim,accent);
                        break;
                    }
                    case 32: // 태엽거미
                    {
                        Paint(0x92553C, 0xE7C088, 0xB67E3F, 0xDDA849);
                        Insect(Bug.Spider);
                        Gear(V(0,.432f,.13f),.172f);
                        break;
                    }
                    case 33: // 청동코뿔소
                    {
                        ClockRhino();
                        break;
                    }
                    case 34: // 종갑거북
                    {
                        Paint(0x535D7D, 0xD7BA79, 0x667E9E, 0xE6B756);
                        Reptilian(Reptile.Turtle);
                        Bell(V(0,.515f,.09f),.205f);
                        break;
                    }
                    case 35: // 자줏빛먹달팽이
                    {
                        Paint(0xAD6C94, 0xE9CCB0, 0x794F80, 0xBD86A5);
                        Conch();
                        Spiral(V(-.192f,.337f,.06f),.145f,belly);
                        break;
                    }
                    case 36: // 접지학
                    {
                        Paint(0xE7D8B8, 0xF1E4C3, 0xBA5953, 0x715342);
                        Avian(Bird.Crane);
                        foreach(int s in Sides) Leaf(V(s*.11f,.43f,0),V(s*.35f,.56f,.27f),V(0,.076f,.028f),.063f,belly);
                        Crest(.86f,-.16f,accent);
                        break;
                    }
                    case 37: // 붓꼬리너구리
                    {
                        Paint(0xA17352, 0xE7D4AC, 0x507F70, 0x503F47);
                        Beast(Mammal.Badger);
                        foreach(int s in Sides) Oval(s*.125f,.391f,-.443f,.063f,.029f,.023f,trim,0,-s*30,-s*16);
                        Gem(V(.12f,.71f,.47f),V(.12f,.81f,.34f),.068f,trim);
                        break;
                    }
                    case 38: // 걷는 금서
                    {
                        LivingFolio();
                        break;
                    }
                    case 39: // 봉랍두꺼비
                    {
                        Paint(0xAC644A, 0xF5D39D, 0xB54449, 0xE3AA56);
                        Reptilian(Reptile.Frog);
                        Disc(V(0,.50f,.065f),Vector3.up,.160f,.067f,accent,accent);
                        Crescent(V(0,.547f,.06f),.064f,trim);
                        break;
                    }
                    case 40: // 꿀방울굼벵이
                    {
                        Paint(0xD79E3C, 0xFBE39C, 0xEEAE3B, 0x895B36);
                        Insect(Bug.Grub);
                        for(int i=0;i<3;i++) Oval(.11f,.25f,.01f+i*.09f,.052f,.073f,.055f,accent);
                        break;
                    }
                    case 41: // 꽃가루말벌
                    {
                        Paint(0x915B33, 0xF6D38C, 0xEBAF40, 0x623F38);
                        Butterfly(true);
                        for(int j=0;j<3;j++) Disc(V(0,.401f,.06f+j*.06f),Vector3.forward,.107f-j*.010f,.027f,trim,accent);
                        break;
                    }
                    case 42: // 등꽃구근
                    {
                        Paint(0xD68E5C, 0xFBE0A5, 0xEFA950, 0x719846);
                        Bulb();
                        Flower(V(0,.48f,0),.30f,8,accent);
                        Leaves(.49f,0,2,trim);
                        break;
                    }
                    case 43: // 밀랍여왕곰
                    {
                        WaxQueen();
                        break;
                    }
                    case 44: // 꿀단지딱정벌레
                    {
                        Paint(0x8F4837, 0xECC078, 0xC77D36, 0xE8AE48);
                        Insect(Bug.Beetle);
                        Oval(0,.40f,.11f,.184f,.158f,.193f,accent);
                        Disc(V(0,.55f,.11f),Vector3.up,.085f,.046f,trim,belly);
                        break;
                    }
                    case 45: // 산호고슴도치
                    {
                        Paint(0xAE7052, 0xF4D6A4, 0xE77961, 0x468B90);
                        Beast(Mammal.Hedgehog);
                        Coral(.43f,.055f);
                        break;
                    }
                    case 46: // 진주해마
                    {
                        Paint(0x4BA59E, 0xF7D8A1, 0xEB9667, 0xF0C475);
                        Sea(Marine.Seahorse);
                        Pearl(V(0,.68f,-.418f),.044f);
                        break;
                    }
                    case 47: // 노래소라게
                    {
                        Paint(0x825B86, 0xEED3A3, 0xD99666, 0xA87554);
                        Conch(true);
                        Disc(V(0,.54f,.22f),V(0,.65f,.75f),.085f,.085f,accent,belly);
                        break;
                    }
                    case 48: // 등불쥐가오리
                    {
                        LighthouseManta();
                        break;
                    }
                    case 49: // 암초바다코끼리
                    {
                        Paint(0xB77263, 0xEFD4A7, 0x4C9E99, 0xD89958);
                        Sea(Marine.Walrus);
                        Coral(.438f,.13f);
                        Star(V(-.20f,.41f,.105f),.083f,trim);
                        break;
                    }
                    case 50: // 등불게
                    {
                        Paint(0xBB6551, 0xF1D5A2, 0xD7A05E, 0x975E59);
                        Insect(Bug.Crab);
                        Lantern(V(0,.43f,.075f),.169f,belly);
                        break;
                    }
                    case 51: // 심지반딧불
                    {
                        Paint(0x685579, 0xE9BB89, 0xEFC363, 0x9B713F);
                        Butterfly(true);
                        Lantern(V(0,.391f,.24f),.099f,0xFFDC70);
                        Flame(V(0,.485f,.24f),.121f);
                        break;
                    }
                    case 52: // 뱃고동소라
                    {
                        Paint(0x9B8093, 0xEAD2BA, 0xBBA3AD, 0x82687D);
                        Conch();
                        Disc(V(0,.52f,.18f),V(0,.69f,.72f),.102f,.11f,accent,trim);
                        break;
                    }
                    case 53: // 닻등문어
                    {
                        HarbourKraken();
                        break;
                    }
                    case 54: // 부표물개
                    {
                        Paint(0xA4A3A6, 0xF5DEB9, 0xD46B50, 0x506F83);
                        Sea(Marine.Seal);
                        Hoop(V(0,.32f,.065f),V(.245f,0,0),V(0,.188f,0),.048f,accent);
                        Disc(V(0,.484f,.19f),Vector3.up,.105f,.14f,accent,belly);
                        Horn(V(0,.53f,.19f),V(0,.67f,.19f),V(0,.75f,.19f),.084f,accent);
                        break;
                    }
                }
            }

            void GlasshouseToOrchard(int species)
            {
                switch(species)
                {
                    case 55: // 창잎카멜레온
                    {
                        Paint(0x83A748, 0xD9D687, 0x56A674, 0x52754D);
                        Reptilian(Reptile.Chameleon);
                        for(int j=0;j<4;j++) Leaf(V(0,.36f,-.14f+j*.105f),V(0,.58f-j*.027f,-.07f+j*.108f),V(.077f,0,0),.034f,accent);
                        break;
                    }
                    case 56: // 수정벌새
                    {
                        Paint(0x77B9C2, 0xE3D2DD, 0xB3A0D6, 0x786C9F);
                        Avian(Bird.Hummer);
                        foreach(int s in Sides) Gem(V(s*.23f,.51f,.015f),V(s*.50f,.76f,.03f),.080f,accent);
                        break;
                    }
                    case 57: // 꽃병도롱뇽
                    {
                        Paint(0xB094BF, 0xF1DDBD, 0x7885B6, 0xDCA756);
                        Reptilian(Reptile.Salamander);
                        Oval(0,.43f,.11f,.140f,.175f,.14f,belly);
                        Disc(V(0,.579f,.11f),Vector3.up,.085f,.09f,accent,trim);
                        Disc(V(0,.631f,.11f),Vector3.up,.102f,.035f,trim,Ink);
                        Flower(V(-.012f,.462f,-.034f),.073f,5,accent);
                        break;
                    }
                    case 58: // 온실공작
                    {
                        GlassFan();
                        break;
                    }
                    case 59: // 유리뿔양
                    {
                        Paint(0xC4ABC7, 0xF3E5DA, 0x9DC8C7, 0xA788BD);
                        Beast(Mammal.Ram);
                        foreach(int s in Sides) Gem(V(s*.16f,.67f,-.27f),V(s*.27f,.96f,-.20f),.072f,accent);
                        Crystals(.54f,.16f,trim);
                        break;
                    }
                    case 60: // 나침반도마뱀
                    {
                        Paint(0x69A08F, 0xEEC484, 0x497B77, 0xD9B366);
                        Reptilian(Reptile.Chameleon);
                        Disc(V(0,.432f,.10f),Vector3.up,.163f,.051f,trim,belly);
                        Hoop(V(0,.465f,.10f),V(.133f,0,0),V(0,0,.133f),.011f,trim);
                        Leaf(V(-.084f,.479f,.18f),V(.082f,.479f,.016f),V(.038f,0,.029f),.014f,accent);
                        break;
                    }
                    case 61: // 모래연매
                    {
                        Paint(0x71604B, 0xE8CE9B, 0xD7784E, 0x715443);
                        Avian(Bird.Hawk);
                        foreach(int s in Sides){
                            var corner=V(s*.51f,.76f,-.14f);
                            Leaf(V(s*.16f,.45f,.15f),corner,V(0,.06f,.15f),.036f,accent);
                            Stem(V(s*.16f,.46f,.15f),corner,.014f,trim);}
                        break;
                    }
                    case 62: // 물통선인장
                    {
                        Paint(0x79A05A, 0xE8D4A3, 0xB58556, 0x6D7644);
                        Bulb();
                        foreach(int s in Sides) Sweep(skin,new[]{V(s*.13f,.30f,0),V(s*.26f,.31f,0),V(s*.28f,.44f,0)},new[]{.072f,.075f,.056f});
                        Disc(V(0,.46f,.10f),Vector3.up,.137f,.195f,accent,trim);
                        Flower(V(0,.58f,.085f),.119f,6,0xE48191);
                        break;
                    }
                    case 63: // 은갑전갈
                    {
                        SabreScorpion();
                        break;
                    }
                    case 64: // 천막아르마딜로
                    {
                        Paint(0xB28E72, 0xF2CE9F, 0xCA7056, 0xC59E59);
                        Beast(Mammal.Armadillo);
                        Shingles(.455f,-.18f,4,accent,belly);
                        TentRoof(.50f,.08f);
                        break;
                    }
                    case 65: // 석탄두더지
                    {
                        Paint(0x6D5963, 0xCBA49B, 0x8D7053, 0xD6AE5A);
                        Beast(Mammal.Mole);
                        Oval(0,.53f,-.29f,.155f,.10f,.13f,accent);
                        Lantern(V(0,.56f,-.39f),.059f,0xF5CB64);
                        for(int j=-1;j<=1;j++) Gem(V(j*.09f,.41f,.15f),V(j*.10f,.57f,.18f),.069f,0x494555);
                        break;
                    }
                    case 66: // 차표까치
                    {
                        Paint(0x435368, 0xEEDFC9, 0xA58151, 0xAA5656);
                        Avian(Bird.Swallow);
                        Disc(V(0,.655f,-.19f),Vector3.up,.135f,.055f,trim,skin);
                        Block(V(.015f,.466f,-.414f),V(.078f,.013f,.058f),belly,14,8);
                        break;
                    }
                    case 67: // 기적부엉이
                    {
                        Paint(0xA08166, 0xEBD39D, 0xA38A64, 0xDBAE5A);
                        Avian(Bird.Owl);
                        foreach(int s in Sides) Leaf(V(s*.083f,.54f,-.23f),V(s*.188f,.72f,-.20f),V(.057f,0,0),.033f,skin);
                        Disc(V(.064f,.28f,-.246f),Vector3.forward,.064f,.05f,trim,accent);
                        break;
                    }
                    case 68: // 기관차들소
                    {
                        RailBull();
                        break;
                    }
                    case 69: // 짐칸거북
                    {
                        Paint(0x67917E, 0xE1CA9B, 0x946E4C, 0xC9A15E);
                        Reptilian(Reptile.Turtle);
                        Block(V(0,.57f,.14f),V(.205f,.129f,.20f),accent);
                        foreach(int s in Sides) Block(V(s*.112f,.588f,.14f),V(.020f,.129f,.207f),trim);
                        break;
                    }
                    case 70: // 능금고슴도치
                    {
                        Paint(0x987954, 0xF0D4A5, 0xB68054, 0x688C50);
                        Beast(Mammal.Hedgehog);
                        Apples(.52f,.09f);
                        break;
                    }
                    case 71: // 씨총다람쥐
                    {
                        Paint(0xAF774C, 0xEFD3A1, 0x927645, 0xBA944B);
                        Beast(Mammal.Squirrel);
                        var aim=V(.34f,.59f,-.20f).normalized;
                        Disc(V(.11f,.53f,-.01f),aim,.073f,.33f,trim,Ink);
                        Disc(V(.11f,.53f,-.01f)+aim*.165f,aim,.10f,.044f,accent,Ink);
                        break;
                    }
                    case 72: // 꽃술박쥐
                    {
                        Paint(0xAF7D9F, 0xE9C1BB, 0xE2A8C0, 0x9C7186);
                        Bat();
                        Flower(V(0,.61f,-.13f),.146f,6,accent);
                        break;
                    }
                    case 73: // 뿌리갈기멧돼지
                    {
                        Rootrunner();
                        break;
                    }
                    case 74: // 접목오소리
                    {
                        Paint(0x73594F, 0xEAD5AB, 0x845C41, 0x91A365);
                        Beast(Mammal.Badger);
                        foreach(int s in Sides) Leaf(V(s*.05f,.478f,-.24f),V(s*.147f,.34f,-.508f),V(.039f,0,0),.020f,Ink);
                        Coral(.46f,.143f);
                        Leaves(.57f,.10f,3,trim);
                        break;
                    }
                    case 75: // 밀가루토끼
                    {
                        Paint(0xE1D1AB, 0xFCF2D8, 0xCBAB7F, 0xB88A83);
                        Beast(Mammal.Rabbit);
                        for(int j=-1;j<=1;j++) Oval(j*.098f,.45f,.115f,.093f,.061f,.088f,belly);
                        break;
                    }
                    case 76: // 바람개비참새
                    {
                        Paint(0xAC8066, 0xF2D9AD, 0xCA6B50, 0x805A43);
                        Avian(Bird.Sparrow);
                        Pinwheel(V(0,.66f,.18f),.188f);
                        break;
                    }
                    case 77: // 풍낭두꺼비
                    {
                        Paint(0x829D60, 0xEBC484, 0xB16A48, 0xC79056);
                        Reptilian(Reptile.Frog);
                        for(int j=0;j<5;j++) Disc(V(0,.47f,.01f+j*.054f),Vector3.forward,.116f+(j%2==0?.028f:0),.045f,accent,trim);
                        Horn(V(0,.48f,.22f),V(0,.53f,.32f),V(0,.57f,.48f),.071f,trim);
                        break;
                    }
                    case 78: // 풍차날개와이번
                    {
                        WindSailWyvern();
                        break;
                    }
                    case 79: // 맷돌숫양
                    {
                        Paint(0x9D8D83, 0xE6D9BC, 0xB7A28C, 0x73665E);
                        Beast(Mammal.Ram);
                        Disc(V(0,.68f,.145f),Vector3.up,.168f,.099f,trim,accent);
                        Stem(V(.093f,.73f,.16f),V(.114f,.82f,.17f),.022f,0x8D6847);
                        break;
                    }
                }
            }

            void WindmillToObservatory(int species)
            {
                switch(species)
                {
                    case 80: // 조개가면새우
                    {
                        Paint(0xBE776D, 0xECCCAC, 0xB38FB5, 0xC17C64);
                        Insect(Bug.Shrimp);
                        for(int j=-2;j<=2;j++) Leaf(V(0,.24f,-.35f),V(j*.06f,.43f-Mathf.Abs(j)*.022f,-.29f),V(.041f,0,0),.026f,belly);
                        break;
                    }
                    case 81: // 리본해룡
                    {
                        Paint(0xAE92B6, 0xE9D4CC, 0xEBB3CC, 0x8BA5C3);
                        Wyrm();
                        foreach(int s in Sides) Sweep(accent,new[]{V(s*.09f,.66f,-.14f),V(s*.24f,.73f,-.02f),V(s*.32f,.61f,.19f),V(s*.29f,.66f,.34f)},new[]{.028f,.042f,.029f,.007f});
                        break;
                    }
                    case 82: // 진주소프라노
                    {
                        Paint(0x86AA98, 0xE7C6AE, 0xC594B9, 0xCAA464);
                        Reptilian(Reptile.Frog);
                        Flower(V(0,.49f,-.24f),.155f,6,accent);
                        for(int i=-2;i<=2;i++) Pearl(V(i*.073f,.24f,-.482f+Mathf.Abs(i)*.038f),.033f);
                        break;
                    }
                    case 83: // 파도막고래
                    {
                        BreachingWhale();
                        break;
                    }
                    case 84: // 악보가오리
                    {
                        Paint(0xB8A68F, 0xEEE1C2, 0x786984, 0xC29958);
                        Sea(Marine.Ray);
                        for(int i=0;i<4;i++) Sweep(trim,new[]{V(-.41f,.46f,.014f+i*.034f),V(0,.498f,-.06f+i*.042f),V(.41f,.46f,.014f+i*.034f)},new[]{.008f,.008f,.008f});
                        foreach(int s in Sides) Oval(s*.24f,.50f,.037f,.029f,.013f,.023f,accent);
                        break;
                    }
                    case 85: // 오팔족제비
                    {
                        Paint(0xBFA8BE, 0xF0DFCE, 0xC8AED6, 0x98C5C5);
                        Beast(Mammal.Weasel);
                        Crystals(.46f,.05f,accent);
                        break;
                    }
                    case 86: // 등잔귀박쥐
                    {
                        Paint(0x826083, 0xEAD0B7, 0xA178A8, 0xE5B15B);
                        Bat();
                        Lantern(V(.084f,.70f,-.12f),.061f,0xFACA66);
                        break;
                    }
                    case 87: // 광차쥐
                    {
                        Paint(0xAF8384, 0xE9C9AF, 0x88716A, 0xC19A57);
                        Beast(Mammal.Mouse);
                        Block(V(0,.19f,.06f),V(.23f,.12f,.26f),accent);
                        foreach(int s in Sides) foreach(float z in new[]{-.10f,.23f}) Disc(V(s*.23f,.07f,z),Vector3.right,.081f,.043f,trim,skin);
                        Crystals(.42f,.13f,0xE5AF58);
                        break;
                    }
                    case 88: // 수정턱천산갑
                    {
                        OpalWheel();
                        break;
                    }
                    case 89: // 광맥소라
                    {
                        Paint(0xC1A6BD, 0xE5CEB5, 0xB69CC6, 0xD9AD62);
                        Conch();
                        Crystals(.49f,.16f,accent);
                        Spiral(V(-.199f,.337f,.06f),.14f,trim);
                        break;
                    }
                    case 90: // 바늘코땃쥐
                    {
                        Paint(0xB99AA2, 0xEBD7C3, 0xA98186, 0xCBAB72);
                        Beast(Mammal.Mouse);
                        Horn(V(0,.31f,-.55f),V(0,.31f,-.66f),V(0,.325f,-.83f),.044f,trim);
                        for(int i=-1;i<=1;i++) Gem(V(i*.078f,.48f,.12f),V(i*.14f,.73f,.24f),.020f,trim);
                        break;
                    }
                    case 91: // 비단꼬리나방
                    {
                        Paint(0xC6ABCB, 0xF1DCCC, 0xAE8BBB, 0xE2BD7B);
                        Butterfly();
                        for(int j=-1;j<=1;j++) Leaf(V(j*.055f,.40f,.20f),V(j*.13f,.48f,.53f),V(.057f,0,0),.029f,belly);
                        break;
                    }
                    case 92: // 골무딱정벌레
                    {
                        Paint(0x796574, 0xD2B9A0, 0xAC98AC, 0xC5A15C);
                        Insect(Bug.Beetle);
                        Sweep(accent,new[]{V(0,.26f,.086f),V(0,.46f,.086f),V(0,.53f,.086f)},new[]{.201f,.157f,.092f},16);
                        Disc(V(0,.29f,.086f),Vector3.up,.214f,.046f,trim,trim);
                        for(int i=0;i<9;i++){float a=i*2*Mathf.PI/9;Oval(.151f*Mathf.Sin(a),.454f,.086f+.151f*Mathf.Cos(a),.018f,.021f,.018f,skin);}
                        break;
                    }
                    case 93: // 베틀팔사마귀
                    {
                        SilkenReaper();
                        break;
                    }
                    case 94: // 실타래고양이
                    {
                        Paint(0xC888AC, 0xEED5C4, 0xB96F98, 0xCFAC65);
                        Beast(Mammal.Cat);
                        Spool(V(0,.49f,.15f),.115f);
                        Oval(.21f,.67f,.47f,.100f,.100f,.097f,accent);
                        break;
                    }
                    case 95: // 별가루담비
                    {
                        Paint(0x8F7EA8, 0xEBDFC4, 0xAB98C3, 0xDAC388);
                        Beast(Mammal.Weasel);
                        for(int j=0;j<3;j++) Star(V((j-1)*.081f,.51f+j*.03f,.13f+j*.08f),.048f,trim);
                        break;
                    }
                    case 96: // 유성제비
                    {
                        Paint(0x685885, 0xEFD2A5, 0xA178A9, 0xDEAE64);
                        Avian(Bird.Swallow);
                        foreach(int s in Sides) Leaf(V(s*.055f,.41f,.18f),V(s*.19f,.44f,.74f),V(.039f,0,0),.023f,trim);
                        break;
                    }
                    case 97: // 궤도해파리
                    {
                        Paint(0x9B86BA, 0xE1CAE0, 0xB6A6CF, 0xDEB764);
                        Tentacles(true);
                        Hoop(V(0,.59f,.004f),V(.34f,.070f,0),V(0,0,.23f),.014f,trim);
                        foreach(int s in Sides) Oval(s*.32f,.59f+s*.065f,0,.039f,.039f,.039f,trim);
                        break;
                    }
                    case 98: // 일식뿔용
                    {
                        SiderealWyrm();
                        break;
                    }
                    case 99: // 천칭거미
                    {
                        Paint(0x75618C, 0xD7BFAB, 0xA390AC, 0xDEB96B);
                        Insect(Bug.Spider);
                        var post=V(0,.68f,.12f);
                        Stem(V(0,.40f,.12f),post,.025f,trim);
                        Stem(post+Vector3.left*.25f,post+Vector3.right*.25f,.023f,trim);
                        foreach(int s in Sides){
                            var top=post+Vector3.right*s*.226f;
                            foreach(int k in Sides) Stem(top,top+V(k*.068f,-.132f,0),.009f,trim);
                            Disc(top+Vector3.down*.139f,Vector3.up,.079f,.027f,trim,accent);}
                        break;
                    }
                }
            }
        }
    }
}
