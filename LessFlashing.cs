using System;
using System.Reflection;
using Modding;

namespace BorrowedLight
{
    /// <summary>
    /// The Less Flashing Lights mod (Arwangha), if it's installed and on (0.9.176). Its "Remove CDash
    /// flashes" option (GlobalSettings.RemoveCrystalDashFlashes) already takes away part of the nail arts'
    /// own flashes; here it is read as meaning all of them, ours included: the trained arts' white screen
    /// flash and the second charge's flash. Read through reflection, so there's no dependency on the mod.
    /// Not installed, turned off in the mod list, or the option off: false, and nothing changes.
    /// </summary>
    internal static class LessFlashing
    {
        private const string ModName = "Less Flashing Lights";
        private static bool looked, logged;
        private static PropertyInfo gsProperty;
        private static FieldInfo cdashField;
        private static MethodInfo getMod;

        public static bool NailArtFlashesOff
        {
            get
            {
                try
                {
                    Look();
                    if (gsProperty == null || cdashField == null) return false;
                    if (!Enabled()) return false;
                    object gs = gsProperty.GetValue(null, null);
                    bool off = gs != null && (bool)cdashField.GetValue(gs);
                    if (!logged)
                    {
                        logged = true;
                        BorrowedLightMod.Instance.Log($"Less Flashing Lights found: \"Remove CDash flashes\" is {(off ? "on, so the trained arts' flashes are left out" : "off")}");
                    }
                    return off;
                }
                catch (Exception) { return false; }
            }
        }

        private static void Look()
        {
            if (looked) return;
            looked = true;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = a.GetType("LessFlashingLights.LessFlashingLights", false); }
                catch (Exception) { continue; }
                if (t == null) continue;
                gsProperty = t.GetProperty("Gs", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                cdashField = gsProperty?.PropertyType.GetField("RemoveCrystalDashFlashes", BindingFlags.Public | BindingFlags.Instance);
                break;
            }
            foreach (MethodInfo m in typeof(ModHooks).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "GetMod") continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length >= 2 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(bool)) { getMod = m; break; }
            }
        }

        /// <summary>Whether the mod is on in the mod list (a togglable mod); if that can't be asked, taken as on.</summary>
        private static bool Enabled()
        {
            if (getMod == null) return true;
            ParameterInfo[] p = getMod.GetParameters();
            var args = new object[p.Length];
            args[0] = ModName;
            args[1] = true;   // only an enabled mod
            for (int i = 2; i < p.Length; i++) args[i] = p[i].ParameterType == typeof(bool) ? (object)false : null;
            object r = getMod.Invoke(null, args);
            return r != null && !(r is bool b && !b);
        }
    }
}
