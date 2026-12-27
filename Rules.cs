using System;

namespace Vantage
{
    public static class Rules
    {
        public const string Gun="GUN", Arh="ARH MISSILES", Sarh="SARH MISSILES",
            Ir="IR MISSILES", Agm="AGM", Bomb="BOMBS", Rockets="ROCKETS";

        [Flags]
        public enum Possible
        {
            None=0, Arh=1, Sarh=2, Ir=4, Agm=8, Gun=16, Bomb=32, Rocket=64,
            Guided=Arh|Sarh|Ir|Agm, All=Guided|Gun|Bomb|Rocket
        }

        public static Possible ForRow(string key)
        {
            switch (key)
            {
                case Arh: return Possible.Arh;
                case Sarh: return Possible.Sarh;
                case Ir: return Possible.Ir;
                case Agm: return Possible.Agm;
                case Gun: return Possible.Gun;
                case Bomb: return Possible.Bomb;
                case Rockets: return Possible.Rocket;
                default: return Possible.None;
            }
        }

        public static string GunCaption(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return Gun;
            name=name.Trim();
            return name.Equals(Gun,StringComparison.OrdinalIgnoreCase) ||
                (name.StartsWith(Gun,StringComparison.OrdinalIgnoreCase) && char.IsWhiteSpace(name[3]))
                ? name : Gun+"  "+name;
        }
        public static string Category(string name, bool bomb, bool gun, bool missile,
            float surface, float air, string seeker, bool rocket)
        {
            if (bomb) return Bomb;
            if (seeker=="ARH" || seeker=="SARH" || seeker=="IR")
            {
                // Radar guidance alone also occurs on anti-ship weapons.
                if (surface>0 && air<=0) return Agm;
                if (air>0 && air>=surface) return seeker+" MISSILES";
                return name;
            }
            if (rocket) return Rockets;
            if (missile && surface>air && (seeker=="OPTICAL" || seeker=="ARM" || seeker=="LASER"))
                return Agm;
            if (missile && surface>0 && air<=0) return Agm;
            if (gun && !missile) return Gun;
            return name;
        }

        public static bool Rising(bool down, ref bool held)
        {
            bool edge = down && !held;
            held = down;
            return edge;
        }
        public static long Add(long sum,int n) => sum<0 || n<0 ? -1 : sum+n;
        public static string State(bool present,bool reliable,long n) =>
            !reliable ? "UNKNOWN" : !present ? "NONE" : n<0 ? "UNKNOWN" : n==0 ? "DEPLETED" : "AVAILABLE";
        public static string Format(long n) => n<0 ? "UNKNOWN" : n==0 ? "DEPLETED" : n.ToString();
        public static string Store(long n,long max,bool confirmed) =>
            !confirmed || n<0 || max<0 || n>max ? "UNKNOWN" :
            max==0 ? "NONE" : n==0 ? "DEPLETED" : n+" / "+max;
        public static string Energy(float n,float max) =>
            !(max>0 && n>=0 && n<=max && max<float.PositiveInfinity) ? "UNKNOWN" :
            string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:0.#} / {1:0.#} kJ",n,max);
    }
}
