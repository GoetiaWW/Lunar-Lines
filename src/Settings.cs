using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace MoonSweepGuide
{
    // All screen lengths are in units of 1/1440 of the game client height.
    public sealed class Vehicle
    {
        public int[] Widths = { 200, 250, 300, 350, 400 };
        public int Upgrade = 100;
        public int Level = 2;
        public int Offset;
        public int BrushY = 647;
        public int Reach = 330;
        public int Taper = 55;

        public int Width { get { return (Widths[Level] * Upgrade + 50) / 100; } }

        public static int Clamp(int n, int min, int max)
        {
            return Math.Max(min, Math.Min(max, n));
        }

        public void Normalize()
        {
            if (Widths == null || Widths.Length != 5) Widths = new Vehicle().Widths;
            for (int i = 0; i < Widths.Length; i++) Widths[i] = Clamp(Widths[i], 30, 1400);
            Level = Clamp(Level, 0, 4);
            Upgrade = Clamp(Upgrade, 25, 400);
            Offset = Clamp(Offset, -600, 600);
            BrushY = Clamp(BrushY, 140, 1350);
            Reach = Clamp(Reach, 50, BrushY - 20);
            Taper = Clamp(Taper, 5, 100);
        }
    }

    public sealed class Settings
    {
        public static readonly string[] Modes = { "Eco", "Normal", "High", "Max", "Full" };
        public Vehicle[] Vehicles = { new Vehicle(), new Vehicle(), new Vehicle(), new Vehicle() };
        public int Slot;
        public bool LinesOnly;

        [XmlIgnore]
        public Vehicle Active { get { return Vehicles[Slot]; } }

        public void Normalize()
        {
            if (Vehicles == null || Vehicles.Length != 4) Vehicles = new Settings().Vehicles;
            Slot = Vehicle.Clamp(Slot, 0, 3);
            for (int i = 0; i < Vehicles.Length; i++)
            {
                if (Vehicles[i] == null) Vehicles[i] = new Vehicle();
                Vehicles[i].Normalize();
            }
        }

        public static Settings Load(string path)
        {
            if (!File.Exists(path)) return new Settings();
            var safe = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 65536 };
            using (var reader = XmlReader.Create(path, safe))
            {
                var s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(reader);
                s.Normalize();
                return s;
            }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            using (var writer = File.Create(temp))
                new XmlSerializer(typeof(Settings)).Serialize(writer, this);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
