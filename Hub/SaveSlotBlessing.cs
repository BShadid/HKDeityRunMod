using System;
using System.IO;
using System.Reflection;
using BorrowedLight.Blessings;
using ItemChanger;
using ItemChanger.UIDefs;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.11.1 (user): on the save file screen, a Borrowed Light run's slot says which blessing it's under: its charm (the
    /// cards' stand-in, until they have pictures of their own) and its name, on the Geo's line.
    ///
    /// The game hands a slot only its own few numbers, so the blessing is read from the file the mods' data is saved in. The
    /// game's own method names that file: MoreSaves, which adds pages of slots, answers through it too.
    /// </summary>
    internal static class SaveSlotBlessing
    {
        private const string Mark = "BorrowedLight Blessing";
        private static readonly MethodInfo path = typeof(GameManager).GetMethod("ModdedSavePath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo geoText = typeof(SaveSlotButton).GetField("geoText", Any);
        private static readonly PropertyInfo index = typeof(SaveSlotButton).GetProperty("SaveSlotIndex", Any);

        public static void Hook()
        {
            On.UnityEngine.UI.SaveSlotButton.PresentSaveSlot += (orig, self, stats) =>
            {
                orig(self, stats);
                try { Show(self); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Save slots: couldn't show a slot's blessing: {e.Message}"); }
            };
        }

        private static void Show(SaveSlotButton slot)
        {
            var geo = geoText?.GetValue(slot) as Text;
            if (geo == null) return;
            Transform row = geo.transform.parent, mine = row.Find(Mark);
            Deity d = index?.GetValue(slot, null) is int number ? BlessingOf(number) : null;
            if (d == null)
            {
                if (mine != null) mine.gameObject.SetActive(false);
                return;
            }
            if (mine == null) mine = Build(row, geo);
            mine.gameObject.SetActive(true);
            mine.Find("Name").GetComponent<Text>().text = d.Name;
            Image icon = mine.Find("Icon").GetComponent<Image>();
            icon.sprite = Icon(d.SpriteCharm);
            icon.enabled = icon.sprite != null;
        }

        private static Transform Build(Transform row, Text geo)
        {
            var go = new GameObject(Mark, typeof(RectTransform));
            go.transform.SetParent(row, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(360f, 56f);
            // The Geo's box ends at 60 on its line, and the playing time begins past 490.
            rt.anchoredPosition = new Vector2(78f, geo.rectTransform.anchoredPosition.y);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(go.transform, false);
            Place(icon, 0f, 56f);
            Image image = icon.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;

            var name = new GameObject("Name", typeof(RectTransform), typeof(Text));
            name.transform.SetParent(go.transform, false);
            Place(name, 66f, 290f);
            Text t = name.GetComponent<Text>();
            t.font = geo.font;
            t.fontSize = geo.fontSize;
            t.fontStyle = geo.fontStyle;
            t.color = geo.color;
            t.material = geo.material;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return go.transform;
        }

        private static void Place(GameObject go, float x, float wide)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(wide, 56f);
        }

        private static Sprite Icon(string item)
        {
            if (string.IsNullOrEmpty(item)) return null;
            if (item.StartsWith("Grimmchild") && Economy.CharmExchange.Icon(40) is Sprite own && own != null) return own;
            return (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value;
        }

        /// <summary>The blessing of the run in this slot, or null if it's no Borrowed Light run.</summary>
        private static Deity BlessingOf(int slot)
        {
            string file = path?.Invoke(null, new object[] { slot }) as string;
            if (file == null || !File.Exists(file)) return null;
            string id = Read(File.ReadAllText(file));
            return id == null ? null : DeityTable.Get(id);
        }

        /// <summary>
        /// The blessing's id in the mods' save data. Searched as text: with a randomizer's placements in it the file can be
        /// megabytes, too much to take apart for one word. Ours is the only data that says "IsBorrowedLight".
        /// </summary>
        internal static string Read(string json)
        {
            string run = ValueOf(json, "IsBorrowedLight", 0, out int at);
            if (run != "true") return null;
            string id = ValueOf(json, "Deity", at, out _);
            return string.IsNullOrEmpty(id) || id == "null" ? null : id;
        }

        private static string ValueOf(string json, string field, int from, out int end)
        {
            end = from;
            string key = "\"" + field + "\"";
            int i = json.IndexOf(key, from, StringComparison.Ordinal);
            if (i < 0) return null;
            i += key.Length;
            while (i < json.Length && (json[i] == ':' || char.IsWhiteSpace(json[i]))) i++;
            int j = i;
            while (j < json.Length && json[j] != ',' && json[j] != '}' && json[j] != '\n' && json[j] != '\r') j++;
            end = j;
            return json.Substring(i, j - i).Trim().Trim('"');
        }
    }
}
