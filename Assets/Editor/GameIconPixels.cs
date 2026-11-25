using System;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    // Source drawings on an integer grid, like the existing status glyphs. No resampling.
    public static class GameIconPixels
    {
        private static readonly Color32 Ink = C(243, 232, 206), Sand = C(184, 170, 140),
            Gold = C(199, 161, 91), Bronze = C(169, 120, 60), Wood = C(108, 72, 55),
            Green = C(103, 155, 116), DeepGreen = C(53, 100, 92),
            Blue = C(103, 174, 197), PaleBlue = C(176, 211, 218),
            Grey = C(125, 139, 150), Stone = C(68, 85, 103),
            Red = C(211, 119, 102), Plum = C(154, 118, 158);
        private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        public static Texture2D Draw(string id, int size)
        {
            var p = new Canvas(size);
            if (id.StartsWith("ability_", StringComparison.Ordinal)) Ability(p, id);
            else if (id.StartsWith("element_", StringComparison.Ordinal)) Element(p, id);
            else if (id.StartsWith("nature_", StringComparison.Ordinal)) Nature(p, id);
            else if (id.StartsWith("map_", StringComparison.Ordinal)) Map(p, id);
            else if (id == "experience")
            {
                p.Poly(Bronze, 4, 13, 16, 24, 28, 13, 24, 9, 16, 16, 8, 9);
                p.Poly(Gold, 4, 23, 16, 31, 28, 23, 24, 19, 16, 25, 8, 19);
                p.Rect(14, 3, 4, 9, Ink);
            }
            else if (id == "identity_unknown")
            {
                p.Poly(Stone, 8, 4, 23, 4, 28, 10, 28, 23, 23, 28, 8, 28, 3, 23, 3, 10);
                p.Line(11, 23, 20, 23, Ink, 2); p.Line(20, 23, 22, 20, Ink, 2);
                p.Line(22, 20, 15, 14, Ink, 2); p.Rect(15, 11, 2, 4, Ink); p.Rect(15, 6, 2, 2, Ink);
            }
            else if (id == "structure_artificial")
            {
                p.Poly(Bronze, 10, 5, 22, 5, 27, 10, 27, 22, 22, 27, 10, 27, 5, 22, 5, 10);
                p.Rect(12, 2, 8, 5, Gold); p.Rect(12, 25, 8, 5, Gold);
                p.Rect(2, 12, 5, 8, Gold); p.Rect(25, 12, 5, 8, Gold);
                p.Rect(10, 10, 12, 12, Stone); p.Rect(13, 13, 6, 6, Ink);
            }
            else Item(p, id);
            return p.Texture();
        }

        private static void Ability(Canvas p, string id)
        {
            if (id == "ability_vision")
            {
                p.Poly(PaleBlue, 2,16, 8,23, 15,26, 23,23, 30,16, 24,9, 16,6, 8,9);
                p.Poly(Stone, 5,16, 10,21, 16,23, 23,20, 27,16, 22,11, 16,9, 10,11);
                p.Ellipse(16,16,5,6,Blue); p.Rect(15,12,2,8,Ink); p.Rect(7,26,2,3,Blue); p.Rect(23,26,2,3,Blue);
            }
            else if (id == "ability_support")
            {
                p.Rect(4,24,24,5,Gold); p.Rect(5,22,22,2,Bronze);
                p.Poly(Ink, 8,3, 8,13, 5,18, 5,21, 8,21, 12,16, 14,13, 14,3);
                p.Poly(Ink, 18,3, 18,13, 21,16, 24,21, 27,21, 27,18, 24,13, 24,3);
                p.Line(15,17,15,21,Gold,2); p.Line(15,21,12,18,Gold); p.Line(16,21,19,18,Gold);
            }
            else if (id == "ability_locked")
            {
                p.Ring(16,22,7,8,3,Sand); p.Rect(6,4,20,17,Bronze); p.Rect(8,6,16,13,Stone);
                p.Ellipse(16,14,2,2,Ink); p.Rect(15,9,2,5,Ink);
            }
            else throw new ArgumentException(id);
        }

        private static void Element(Canvas p, string id)
        {
            switch (id)
            {
                case "element_neutral": p.Ring(16, 16, 11, 11, 2, Ink); p.Rect(14, 14, 4, 4, Ink); break;
                case "element_fire":
                    p.Poly(Red, 15, 29, 20, 23, 20, 18, 25, 22, 27, 14, 24, 7, 19, 4, 11, 4, 6, 9, 5, 15, 10, 23, 11, 16, 15, 21);
                    p.Poly(Gold, 16, 23, 19, 16, 22, 13, 21, 8, 16, 6, 11, 8, 11, 13);
                    p.Poly(Ink, 16, 16, 19, 10, 17, 7, 14, 8); break;
                case "element_water":
                    p.Poly(Blue, 16, 29, 24, 17, 26, 11, 24, 6, 19, 3, 12, 3, 7, 6, 5, 11, 7, 17);
                    p.Poly(DeepGreen, 24, 16, 24, 9, 20, 5, 12, 5, 9, 8, 16, 8, 21, 12);
                    p.Line(12, 19, 9, 13, PaleBlue, 2); break;
                case "element_earth":
                    p.Poly(Bronze, 4, 10, 10, 23, 21, 27, 27, 18, 28, 8, 21, 4, 9, 4);
                    p.Poly(Gold, 5, 12, 11, 23, 20, 25, 16, 15);
                    p.Line(17, 15, 23, 18, Sand); p.Line(17, 15, 14, 6, Wood); break;
                case "element_air":
                    p.Line(4, 20, 22, 20, Ink, 2); p.Line(22, 20, 26, 24, Ink, 2);
                    p.Line(26, 24, 24, 27, Ink, 2); p.Line(24, 27, 20, 27, Ink, 2);
                    p.Line(6, 14, 26, 14, PaleBlue, 2); p.Line(26, 14, 28, 11, PaleBlue, 2);
                    p.Line(28, 11, 25, 8, PaleBlue, 2); p.Line(25, 8, 22, 8, PaleBlue, 2);
                    p.Line(4, 7, 17, 7, Blue, 2); break;
                case "element_philotes":
                    p.Line(15, 4, 15, 18, Ink, 2);
                    p.Poly(Green, 15, 16, 7, 17, 3, 25, 11, 25, 16, 20);
                    p.Poly(DeepGreen, 17, 17, 18, 23, 27, 27, 28, 20, 23, 16);
                    p.Line(6, 23, 13, 18, Ink); p.Line(20, 19, 25, 24, Green); break;
                case "element_neikos":
                    p.Poly(Plum, 3, 17, 6, 23, 12, 28, 19, 28, 26, 23, 29, 17);
                    p.Line(5, 17, 27, 17, Sand, 2); p.Rect(13, 8, 6, 8, Ink);
                    p.Line(15, 8, 8, 4, Sand); p.Line(16, 8, 23, 4, Sand);
                    p.Line(15, 7, 15, 3, Sand); p.Rect(8, 21, 3, 2, Ink); break;
                default: throw new ArgumentException(id);
            }
        }

        private static void Person(Canvas p, int x, bool small)
        {
            if (small)
            {
                p.Ellipse(x + 6, 23, 4, 5, Ink); p.Rect(x + 4, 14, 5, 5, Sand);
                p.Poly(Ink, x, 8, x + 3, 14, x + 10, 14, x + 13, 8); return;
            }
            p.Ellipse(16, 23, 6, 6, Ink); p.Rect(13, 12, 6, 6, Sand);
            p.Poly(Ink, 5, 5, 8, 12, 13, 14, 19, 14, 24, 12, 27, 5);
        }

        private static void Feather(Canvas p, int x, bool small)
        {
            int width = small ? 12 : 21;
            p.Poly(PaleBlue, x, 6, x + 2, 19, x + width - 4, 28, x + width, 28,
                x + width, 22, x + 7, 9);
            p.Line(x + 1, 6, x + width - 2, 26, Ink);
            for (int i = 0; i < 3; i++) p.Line(x + 3 + i * 2, 12 + i * 4, x + width - 2, 15 + i * 4, Blue);
        }

        private static void Horns(Canvas p, int x, bool small)
        {
            int w = small ? 12 : 25, m = small ? 3 : 5;
            p.Poly(Red, x, 24, x + 3, 28, x + 2, 20, x + m, 13, x + m, 7,
                x + 1, 10, x, 16);
            p.Poly(Red, x + w, 24, x + w - 3, 28, x + w - 2, 20, x + w - m, 13,
                x + w - m, 7, x + w - 1, 10, x + w, 16);
        }

        private static void Nature(Canvas p, string id)
        {
            switch (id)
            {
                case "nature_human": Person(p, 0, false); break;
                case "nature_angelic": Feather(p, 5, false); break;
                case "nature_demonic": Horns(p, 3, false); break;
                case "nature_human_angelic": Person(p, 2, true); Feather(p, 18, true); break;
                case "nature_human_demonic": Person(p, 2, true); Horns(p, 18, true); break;
                case "nature_angelic_demonic": Feather(p, 1, true); Horns(p, 18, true); break;
                default: throw new ArgumentException(id);
            }
        }

        private static void Map(Canvas p, string id)
        {
            switch (id)
            {
                case "map_shop":
                    p.Rect(6, 5, 2, 16, Bronze); p.Rect(24, 5, 2, 16, Bronze); p.Rect(7, 5, 18, 6, Gold);
                    p.Poly(Ink, 3, 20, 7, 27, 24, 27, 29, 20);
                    p.Rect(10, 20, 3, 5, Bronze); p.Rect(20, 20, 3, 5, Bronze); break;
                case "map_inn":
                    p.Rect(4, 5, 2, 20, Bronze); p.Rect(26, 5, 2, 13, Bronze);
                    p.Rect(6, 10, 21, 8, Ink); p.Rect(7, 18, 7, 4, Sand); p.Line(5, 9, 27, 9, Gold, 2); break;
                case "map_home":
                    p.Poly(Gold, 3, 17, 16, 29, 29, 17); p.Rect(7, 5, 18, 13, Ink);
                    p.Rect(13, 5, 6, 10, Stone); p.Rect(9, 18, 14, 2, Bronze); break;
                case "map_camp":
                    p.Poly(Ink, 3, 7, 15, 27, 29, 7); p.Poly(Stone, 15, 23, 16, 8, 25, 8);
                    p.Line(3, 6, 29, 6, Gold, 2); p.Line(16, 28, 16, 31, Gold, 2); break;
                case "map_selection":
                    p.Rect(1, 1, 30, 2, Gold); p.Rect(1, 29, 30, 2, Gold);
                    p.Rect(1, 3, 2, 26, Gold); p.Rect(29, 3, 2, 26, Gold); break;
                case "map_npc":
                    p.Ellipse(16, 16, 10, 10, C(255, 255, 255)); break;
                case "map_quest":
                    p.Poly(Gold, 16, 29, 28, 16, 16, 3, 4, 16);
                    p.Rect(15, 14, 3, 10, Ink); p.Rect(15, 8, 3, 3, Ink); break;
                case "map_exit":
                    p.Rect(5, 5, 3, 23, Ink); p.Rect(5, 25, 18, 3, Ink); p.Rect(21, 21, 3, 6, Ink);
                    p.Line(13, 13, 28, 13, Gold, 2); p.Line(28, 13, 23, 18, Gold, 2);
                    p.Line(28, 13, 23, 8, Gold, 2); break;
                case "map_landmark":
                    p.Poly(Sand, 10, 8, 10, 25, 16, 29, 22, 25, 22, 8);
                    p.Rect(6, 4, 20, 4, Bronze); p.Rect(14, 13, 4, 8, Ink); break;
                case "map_city":
                    p.Rect(5, 5, 22, 16, Sand); p.Rect(3, 21, 6, 6, Gold); p.Rect(13, 21, 6, 6, Gold);
                    p.Rect(23, 21, 6, 6, Gold); p.Rect(13, 5, 6, 10, Stone); break;
                default: throw new ArgumentException(id);
            }
        }

        private static void Bottle(Canvas p, Color32 liquid, bool round, int x = 16)
        {
            p.Rect(x + 8, 47, 16, 7, Wood); p.Rect(x + 9, 36, 14, 11, PaleBlue);
            if (round) p.Ellipse(x + 16, 23, 15, 17, PaleBlue);
            else p.Poly(PaleBlue, x, 8, x, 32, x + 9, 39, x + 23, 39, x + 32, 32, x + 32, 8);
            p.Rect(x + 4, 10, 24, 19, liquid); p.Rect(x + 3, 17, 3, 16, Ink);
            p.Line(x + 10, 44, x + 20, 44, Ink, 2);
        }

        private static void Crystal(Canvas p, Color32 body, Color32 light)
        {
            p.Poly(body, 13, 14, 11, 29, 28, 55, 43, 49, 52, 20, 39, 8, 24, 6);
            p.Poly(light, 14, 28, 28, 52, 32, 30, 24, 8);
            p.Line(32, 30, 43, 48, Ink); p.Line(32, 30, 48, 21, Stone);
        }

        private static void Bowl(Canvas p, Color32 content)
        {
            p.Poly(content, 9, 28, 20, 43, 30, 39, 39, 47, 54, 28);
            p.Poly(Sand, 7, 29, 57, 29, 50, 13, 42, 8, 21, 8, 14, 13);
            p.Line(9, 29, 55, 29, Ink, 3); p.Line(19, 13, 44, 13, Bronze, 2);
        }

        private static void Rock(Canvas p, Color32 color)
        {
            p.Poly(color, 7, 22, 17, 43, 35, 51, 52, 40, 57, 18, 44, 8, 21, 7);
            p.Poly(Grey, 9, 24, 18, 41, 34, 48, 29, 28, 20, 13);
            p.Line(30, 28, 49, 38, Sand); p.Line(30, 28, 43, 10, Stone);
        }

        private static void Item(Canvas p, string id)
        {
            switch (id)
            {
                case "bronze_powder":
                    p.Poly(Wood, 11, 10, 10, 26, 20, 43, 18, 51, 40, 51, 38, 43, 48, 27, 47, 10);
                    p.Line(19, 43, 40, 43, Sand, 3); p.Rect(20, 20, 19, 10, Bronze);
                    p.Rect(46, 6, 4, 4, Gold); p.Rect(53, 13, 3, 3, Gold); p.Rect(49, 25, 2, 2, Gold); break;
                case "clear_infusion": Bottle(p, DeepGreen, false); p.Line(32, 16, 38, 26, Green, 2); break;
                case "golden_sip":
                    p.Poly(Bronze, 11, 43, 47, 43, 42, 13, 34, 8, 23, 8, 16, 13);
                    p.Ring(49, 31, 9, 10, 3, Gold); p.Ellipse(29, 43, 17, 5, Gold);
                    p.Line(20, 37, 22, 17, Ink, 2); break;
                case "linen_bandage":
                    p.Poly(Sand, 10, 20, 16, 31, 49, 16, 55, 10, 40, 7);
                    p.Rect(9, 25, 24, 22, Ink); p.Ellipse(33, 36, 17, 16, Sand);
                    p.Ring(34, 36, 13, 12, 3, Ink); p.Ellipse(34, 36, 5, 5, Wood);
                    p.Line(15, 27, 22, 25, Gold, 2); break;
                case "medicinal_poultice":
                    p.Poly(Sand, 7, 15, 15, 40, 44, 44, 57, 20, 48, 10, 17, 7);
                    p.Poly(Ink, 9, 17, 29, 33, 55, 21, 45, 12, 19, 10);
                    p.Line(30, 17, 33, 45, DeepGreen, 3);
                    p.Poly(Green, 32, 40, 21, 41, 18, 51, 29, 49);
                    p.Poly(DeepGreen, 34, 40, 36, 52, 47, 55, 44, 43); break;
                case "memory_fragment":
                    p.Poly(Plum, 8, 17, 20, 33, 17, 49, 37, 55, 51, 37, 40, 24, 44, 10, 25, 7);
                    p.Poly(Gold, 17, 20, 27, 48, 37, 50, 36, 27, 29, 14);
                    p.Line(25, 30, 37, 36, Ink, 2); p.Line(25, 30, 28, 21, Ink, 2); break;
                case "preserved_breath":
                    Bottle(p, Blue, true); p.Line(24, 23, 33, 28, Ink, 2); p.Line(33, 28, 40, 25, Ink, 2);
                    p.Line(25, 17, 35, 17, Ink, 2); p.Rect(25, 52, 14, 4, Gold); break;
                case "purified_salt": Bowl(p, Ink); p.Line(22, 35, 26, 40, PaleBlue, 2); p.Rect(39, 36, 3, 3, PaleBlue); break;
                case "resonant_fragment": Crystal(p, DeepGreen, Green); p.Line(33, 21, 38, 42, PaleBlue, 2); break;
                case "still_water":
                    p.Rect(21, 43, 22, 7, Wood); p.Rect(23, 35, 18, 8, PaleBlue);
                    p.Poly(PaleBlue, 8, 13, 8, 29, 23, 36, 41, 36, 56, 29, 56, 13);
                    p.Rect(12, 15, 40, 12, Blue); p.Line(15, 28, 49, 28, Ink, 2); break;
                case "taut_cord":
                    p.Rect(7, 9, 6, 18, Wood); p.Rect(48, 36, 6, 18, Wood);
                    p.Line(10, 21, 51, 41, Sand, 5); p.Line(11, 23, 52, 43, Gold);
                    for (int i = 0; i < 5; i++) p.Line(16 + i * 7, 22 + i * 3, 18 + i * 7, 28 + i * 3, Bronze); break;
                case "three_villages_preparation":
                    for (int i = 0; i < 3; i++)
                    {
                        int x = 8 + i * 17; p.Rect(x + 3, 43, 10, 7, Wood); p.Rect(x + 2, 14, 12, 29, PaleBlue);
                        p.Rect(x + 4, 16, 8, 18 + i * 3, i == 0 ? Green : i == 1 ? Red : Gold);
                    }
                    p.Line(9, 24, 55, 24, Bronze, 4); p.Line(14, 10, 51, 10, Sand, 3); break;
                case "vein_core":
                    Rock(p, DeepGreen); p.Line(20, 13, 33, 29, Green, 4); p.Line(33, 29, 47, 36, Green, 3);
                    p.Poly(PaleBlue, 27, 28, 34, 41, 41, 30, 34, 19); break;
                case "waking_salts":
                    p.Poly(Wood, 11, 11, 10, 32, 22, 42, 22, 53, 41, 53, 41, 42, 53, 32, 52, 11);
                    p.Rect(23, 50, 17, 7, Red); p.Rect(18, 15, 29, 14, Sand);
                    p.Poly(Ink, 25, 18, 30, 30, 36, 28, 42, 18); p.Rect(51, 5, 5, 5, Ink); break;
                case "abyss_scale":
                    p.Poly(Stone, 31, 55, 51, 36, 47, 18, 32, 6, 16, 18, 12, 36);
                    p.Poly(DeepGreen, 31, 50, 42, 35, 40, 21, 32, 12, 23, 23, 21, 36);
                    p.Line(17, 35, 30, 47, Blue, 2); p.Rect(29, 49, 5, 4, Ink); break;
                case "amber_thread":
                    p.Line(12, 47, 21, 53, Sand, 2); p.Line(21, 53, 44, 43, Sand, 2);
                    p.Line(44, 43, 47, 22, Sand, 2); p.Line(47, 22, 23, 11, Sand, 2);
                    p.Line(23, 11, 13, 22, Sand, 2); p.Line(13, 22, 12, 47, Sand, 2);
                    p.Ellipse(22, 13, 6, 8, Bronze); p.Ellipse(22, 15, 3, 4, Gold); break;
                case "amber_vial":
                    p.Rect(25, 48, 14, 7, Bronze); p.Rect(27, 37, 10, 11, PaleBlue);
                    p.Poly(PaleBlue, 20, 10, 15, 23, 22, 37, 42, 37, 49, 23, 44, 10);
                    p.Ellipse(32, 22, 11, 12, Gold); p.Line(23, 23, 24, 31, Ink, 2); break;
                case "bare_stone": Rock(p, Grey); break;
                case "broken_mask":
                    p.Poly(Ink, 13, 47, 27, 55, 49, 48, 52, 29, 41, 13, 29, 6, 17, 15, 10, 30);
                    p.Poly(Sand, 35, 51, 49, 47, 49, 30, 39, 15, 32, 11, 30, 24, 38, 32, 31, 41);
                    p.Line(32, 52, 28, 40, Stone, 2); p.Line(28, 40, 35, 32, Stone, 2);
                    p.Line(35, 32, 26, 20, Stone, 2); p.Rect(18, 34, 8, 4, Stone); p.Rect(37, 34, 8, 4, Stone); break;
                case "broken_seal":
                    p.Ellipse(31, 31, 24, 24, Bronze); p.Ring(31, 31, 18, 18, 2, Gold);
                    p.Line(15, 14, 46, 47, Ink, 2); p.Line(27, 8, 25, 25, new Color32(), 4);
                    p.Line(25, 25, 37, 34, new Color32(), 4); p.Line(37, 34, 35, 55, new Color32(), 4); break;
                case "bulkhead_stone":
                    p.Poly(Grey, 13, 9, 13, 48, 44, 55, 52, 45, 52, 9);
                    p.Rect(19, 14, 26, 32, Stone); p.Rect(23, 19, 4, 23, Sand); p.Rect(35, 19, 4, 23, Sand);
                    p.Rect(22, 27, 18, 4, Gold); break;
                case "common_cup":
                    p.Poly(Bronze, 14, 36, 49, 36, 44, 20, 36, 16, 36, 11, 48, 7, 16, 7, 28, 11, 28, 16, 20, 20);
                    p.Ring(12, 29, 7, 8, 3, Gold); p.Ring(51, 29, 7, 8, 3, Gold);
                    p.Ellipse(32, 36, 17, 4, Gold); p.Line(23, 22, 39, 22, Sand, 2); break;
                case "current_ring":
                    p.Ring(32, 31, 24, 22, 6, Bronze); p.Line(15, 46, 28, 51, Gold, 3);
                    p.Line(24, 13, 37, 13, Blue, 3); p.Line(37, 13, 49, 23, Blue, 3);
                    p.Line(45, 42, 49, 32, PaleBlue, 2); break;
                case "drivers_rope":
                    p.Ring(26, 34, 18, 17, 5, Bronze); p.Ring(26, 34, 11, 10, 3, Sand);
                    p.Line(40, 31, 54, 11, Sand, 4); p.Line(12, 22, 11, 7, Gold, 4);
                    p.Line(18, 48, 25, 50, Ink, 2); break;
                case "open_knot":
                    p.Line(8, 17, 32, 42, Sand, 5); p.Line(32, 42, 49, 25, Sand, 5);
                    p.Line(49, 25, 36, 14, Sand, 5); p.Line(36, 14, 18, 36, Sand, 5);
                    p.Line(18, 36, 31, 51, Sand, 5); p.Line(29, 30, 38, 21, Gold, 3); break;
                case "pit_tooth":
                    p.Poly(Ink, 17, 50, 39, 54, 48, 41, 41, 24, 31, 13, 14, 6, 22, 25, 23, 38);
                    p.Poly(Sand, 35, 49, 45, 40, 37, 24, 21, 12, 30, 29);
                    p.Ellipse(28, 44, 3, 3, Wood); break;
                case "resonant_stone":
                    Rock(p, Stone); p.Line(17, 26, 28, 37, PaleBlue, 3); p.Line(28, 37, 41, 31, Blue, 3);
                    p.Line(41, 31, 31, 19, Green, 3); p.Line(31, 19, 22, 22, PaleBlue, 3); break;
                case "salt_crystal":
                    p.Poly(PaleBlue, 8, 13, 6, 32, 16, 47, 24, 36, 32, 56, 41, 44, 48, 49, 56, 26, 48, 10, 23, 6);
                    p.Poly(Ink, 26, 15, 25, 37, 32, 53, 38, 42, 37, 18);
                    p.Line(10, 31, 17, 20, Blue, 2); p.Line(44, 32, 49, 45, Ink, 2); break;
                case "salt_eye":
                    p.Poly(Sand, 5, 31, 16, 43, 32, 49, 47, 43, 58, 31, 47, 18, 32, 12, 16, 18);
                    p.Poly(Ink, 10, 31, 20, 39, 32, 43, 45, 38, 52, 31, 44, 24, 32, 18, 20, 23);
                    p.Ellipse(32, 31, 8, 10, Bronze); p.Ellipse(32, 31, 3, 6, Stone); break;
                case "unbroken_thread":
                    p.Line(7, 17, 18, 30, Ink, 3); p.Line(18, 30, 27, 24, Ink, 3);
                    p.Line(27, 24, 35, 38, Ink, 3); p.Line(35, 38, 47, 29, Ink, 3);
                    p.Line(47, 29, 55, 45, Ink, 3); p.Ring(35, 37, 7, 7, 2, Gold);
                    p.Rect(5, 12, 4, 7, Sand); p.Rect(54, 44, 4, 8, Sand); break;
                case "white_fragment":
                    p.Poly(Ink, 9, 17, 18, 35, 14, 49, 38, 55, 52, 29, 40, 23, 35, 8, 22, 12);
                    p.Poly(PaleBlue, 18, 34, 36, 51, 34, 28, 21, 13); p.Line(37, 48, 46, 30, Sand, 2); break;
                case "bronze":
                    p.Poly(Bronze, 8, 13, 8, 24, 25, 32, 43, 25, 43, 14, 27, 7);
                    p.Poly(Gold, 8, 24, 25, 32, 43, 25, 26, 17);
                    p.Poly(Bronze, 21, 35, 26, 46, 49, 52, 56, 43, 49, 34);
                    p.Poly(Gold, 26, 46, 48, 51, 55, 43, 33, 39); break;
                case "gf01_inscribed_weight":
                    p.Poly(Bronze, 12, 12, 18, 43, 44, 43, 52, 12);
                    p.Rect(21, 43, 20, 7, Sand); p.Ellipse(31, 50, 8, 6, Bronze);
                    p.Line(23, 20, 23, 34, Ink, 2); p.Line(23, 34, 38, 34, Ink, 2);
                    p.Line(30, 26, 38, 20, Gold, 2); break;
                default: throw new ArgumentException("No game icon drawing: " + id);
            }
        }

        private sealed class Canvas
        {
            private readonly int size;
            private readonly Color32[] pixels;
            public Canvas(int size) { this.size = size; pixels = new Color32[size * size]; }
            private void Dot(int x, int y, Color32 color)
            { if (x > 0 && y > 0 && x < size - 1 && y < size - 1) pixels[y * size + x] = color; }
            public void Rect(int x, int y, int width, int height, Color32 color)
            { for (int a = x; a < x + width; a++) for (int b = y; b < y + height; b++) Dot(a, b, color); }
            public void Line(int x, int y, int endX, int endY, Color32 color, int thickness = 1)
            {
                int dx = Math.Abs(endX - x), sx = x < endX ? 1 : -1, dy = -Math.Abs(endY - y), sy = y < endY ? 1 : -1, error = dx + dy;
                while (true)
                {
                    Rect(x, y, thickness, thickness, color); if (x == endX && y == endY) return;
                    int twice = 2 * error;
                    if (twice >= dy) { error += dy; x += sx; } if (twice <= dx) { error += dx; y += sy; }
                }
            }
            public void Poly(Color32 color, params int[] xy)
            {
                for (int y = 1; y < size - 1; y++) for (int x = 1; x < size - 1; x++)
                {
                    bool inside = false; float px = x + .5f, py = y + .5f;
                    for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                        if ((xy[i + 1] > py) != (xy[j + 1] > py) &&
                            px < (xy[j] - xy[i]) * (py - xy[i + 1]) / (xy[j + 1] - xy[i + 1]) + xy[i]) inside = !inside;
                    if (inside) Dot(x, y, color);
                }
            }
            public void Ellipse(int x, int y, int rx, int ry, Color32 color)
            {
                for (int b = y - ry; b <= y + ry; b++) for (int a = x - rx; a <= x + rx; a++)
                    if ((a - x) * (a - x) * ry * ry + (b - y) * (b - y) * rx * rx <= rx * rx * ry * ry) Dot(a, b, color);
            }
            public void Ring(int x, int y, int rx, int ry, int thickness, Color32 color)
            { Ellipse(x, y, rx, ry, color); Ellipse(x, y, rx - thickness, ry - thickness, new Color32()); }
            public Texture2D Texture()
            {
                var output = new Color32[pixels.Length];
                for (int y = 1; y < size - 1; y++) for (int x = 1; x < size - 1; x++)
                    if (pixels[y * size + x].a != 0)
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                            output[(y + dy) * size + x + dx] = C(8, 12, 21);
                for (int i = 0; i < pixels.Length; i++) if (pixels[i].a != 0) output[i] = pixels[i];
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.SetPixels32(output); texture.Apply(); return texture;
            }
        }
    }
}
