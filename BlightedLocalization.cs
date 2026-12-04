using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Newtonsoft.Json.Linq;

namespace BlightedHeart
{
    // 1.2.3: every string a player sees is a "$bwh_" token, translated by Valheim's own Localization through Jotunn.
    //
    // Where a translation comes from (later wins, key by key):
    //   1. English, compiled in below: the fallback that is always there, so a token can never show as "[bwh_...]".
    //   2. Translations/<Language>/blightedheart.json, embedded in the DLL (English is the source file for translators).
    //   3. BepInEx/config/BlightedHeart/Translations/<Language>/*.json on the player's own machine: an admin or a
    //      player can fix a string or add a language without a rebuild. A broken file is logged and skipped.
    // Jotunn adds every English word first and then the player's language on top, so a key a language lacks stays English.
    // <Language> is Valheim's own name for it: German, French, Spanish, Portuguese_Brazilian, Russian, Polish, Chinese,
    // Korean, Japanese, ... (Localization.LocalizationConstants).
    public static class BlightedText
    {
        // Item names are built from three words Valheim translates one by one: "$bwh_item_blighted $item_sword_bronze
        // $bwh_suffix_serpent". A language that wants a different order can leave the prefix empty and say it all in the suffix.
        public const string ItemPrefix = "$bwh_item_blighted";
        public const string SuffixSerpent = "$bwh_suffix_serpent";
        public const string SuffixWraith = "$bwh_suffix_wraith";
        public const string SuffixBlight = "$bwh_suffix_blight";
        public const string SuffixBastion = "$bwh_suffix_bastion";

        public const string EffectWeaponSerpent = "$bwh_effect_weapon_serpent";
        public const string EffectWeaponWraith = "$bwh_effect_weapon_wraith";
        public const string EffectWeaponBlight = "$bwh_effect_weapon_blight";
        public const string EffectArmorBastion = "$bwh_effect_armor_bastion";
        public const string EffectArmorSerpent = "$bwh_effect_armor_serpent";
        public const string EffectArmorWraith = "$bwh_effect_armor_wraith";
        public const string EffectArmorBlight = "$bwh_effect_armor_blight";

        public const string HeartName = "$bwh_heart_name";
        public const string HudBlighted = "$bwh_hud_blighted";       // "Blighted $1": a Sub-Boss on the health bar
        public const string HudUnknown = "$bwh_hud_unknown";

        public const string MsgNeedOffering = "$bwh_msg_need_offering";   // "Need $1 $2": amount, item
        public const string MsgAwakens = "$bwh_msg_awakens";
        public const string MsgPurified = "$bwh_msg_purified";
        public const string MsgWave = "$bwh_msg_wave";

        // The English source. Translations/English/blightedheart.json must say exactly the same (tools/check_translations.py).
        public static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "bwh_item_blighted", "Blighted" },
            { "bwh_suffix_serpent", "of the Serpent" },
            { "bwh_suffix_wraith", "of the Wraith" },
            { "bwh_suffix_blight", "of the Blight" },
            { "bwh_suffix_bastion", "of the Bastion" },
            { "bwh_effect_weapon_serpent", "Attacks deal additional poison damage." },
            { "bwh_effect_weapon_wraith", "Attacks deal additional spirit damage." },
            { "bwh_effect_weapon_blight", "Attacks deal increased physical, poison, and spirit damage." },
            { "bwh_effect_armor_bastion", "Increased armor rating and durability." },
            { "bwh_effect_armor_serpent", "Grants resistance to Poison." },
            { "bwh_effect_armor_wraith", "Grants resistance to Spirit damage." },
            { "bwh_effect_armor_blight", "Increased armor and resistance to Poison and Spirit." },
            { "bwh_subboss_hivebrute", "Hive Brute" },
            { "bwh_subboss_rootstalker", "Rootstalker" },
            { "bwh_subboss_gorgemaw", "Gorgemaw" },
            { "bwh_subboss_eyeblightseer", "Eyeblight Seer" },
            { "bwh_subboss_barkboundhusk", "Barkbound Husk" },
            { "bwh_subboss_broodhusk", "Broodhusk" },
            { "bwh_heart_name", "Blighted World Heart" },
            { "bwh_hud_blighted", "Blighted $1" },
            { "bwh_hud_unknown", "Unknown" },
            { "bwh_msg_need_offering", "Need $1 $2" },
            { "bwh_msg_awakens", "The Blighted World Heart awakens!" },
            { "bwh_msg_purified", "The Blighted World Heart has been purified!" },
            { "bwh_msg_wave", "The Blighted World Heart cries out for the fallen..." },
        };

        // Messages sent to OTHER players (Player.MessageAllInRange) still travel as the English text every version before
        // 1.2.3 sent, so a 1.2.2 player in the same fight (Jotunn lets 1.2.x join 1.2.x) reads English instead of a raw
        // token. The receiving 1.2.3 client swaps the English text for its token just before the message is shown.
        public static readonly Dictionary<string, string> WireToToken = new Dictionary<string, string>
        {
            { English["bwh_msg_purified"], MsgPurified },
            { English["bwh_msg_wave"], MsgWave },
        };

        public static string Wire(string token) => English[token.TrimStart('$')];

        /// <summary>Translates a text of $tokens into the player's language, $1.. replaced by words. Never throws.</summary>
        public static string L(string text, params string[] words)
        {
            try
            {
                if (Localization.m_instance != null) return Localization.instance.Localize(text, words);
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogDebug($"[BlightedHeart] Localize('{text}') failed, using English: {ex.Message}");
            }
            return InsertWords(English.TryGetValue(text.TrimStart('$'), out string en) ? en : text, words);
        }

        private static string InsertWords(string text, string[] words)
        {
            for (int i = 0; words != null && i < words.Length; i++) text = text.Replace("$" + (i + 1), words[i]);
            return text;
        }
    }

    public static class BlightedLocalization
    {
        public const string ResourcePrefix = "BlightedHeart.Translations.";
        public static string OverrideDir => Path.Combine(Paths.ConfigPath, "BlightedHeart", "Translations");
        public const string TemplateFile = "TEMPLATE-English.json";

        /// <summary>Languages and token counts loaded, for the log and the test driver.</summary>
        public static readonly Dictionary<string, int> Loaded = new Dictionary<string, int>();

        // Called from Awake, before Valheim builds its Localization: Jotunn applies the words in FejdStartup.SetupGui and
        // again after every language switch (Localization.SetupLanguage).
        public static void Setup()
        {
            var merged = new Dictionary<string, Dictionary<string, string>>();
            merged["English"] = new Dictionary<string, string>(BlightedText.English);

            try { LoadEmbedded(merged); }
            catch (Exception ex) { Jotunn.Logger.LogWarning($"[BlightedHeart] Built-in translations not loaded (English stays): {ex.Message}"); }

            try { LoadOverrides(merged); }
            catch (Exception ex) { Jotunn.Logger.LogWarning($"[BlightedHeart] Translation overrides not loaded: {ex.Message}"); }

            CustomLocalization loc = LocalizationManager.Instance.GetLocalization();
            foreach (var lang in merged)
            {
                try
                {
                    loc.AddTranslation(lang.Key, lang.Value);
                    Loaded[lang.Key] = lang.Value.Count;
                }
                catch (Exception ex)
                {
                    Jotunn.Logger.LogWarning($"[BlightedHeart] Language '{lang.Key}' skipped: {ex.Message}");
                }
            }

            var parts = new List<string>();
            foreach (var kv in Loaded) parts.Add($"{kv.Key} {kv.Value}");
            Jotunn.Logger.LogInfo($"[BlightedHeart] Localization: {Loaded.Count} languages ({string.Join(", ", parts)}) of {BlightedText.English.Count} tokens.");

            WriteTemplate();
        }

        private static void LoadEmbedded(Dictionary<string, Dictionary<string, string>> merged)
        {
            Assembly asm = typeof(BlightedLocalization).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (!name.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !name.EndsWith(".json", StringComparison.Ordinal)) continue;
                string lang = name.Substring(ResourcePrefix.Length, name.Length - ResourcePrefix.Length - ".json".Length);
                try
                {
                    using (Stream s = asm.GetManifestResourceStream(name))
                    using (var r = new StreamReader(s, Encoding.UTF8))
                    {
                        Merge(merged, lang, r.ReadToEnd(), "built-in " + lang);
                    }
                }
                catch (Exception ex)
                {
                    Jotunn.Logger.LogWarning($"[BlightedHeart] Built-in {lang} translation skipped: {ex.Message}");
                }
            }
        }

        private static void LoadOverrides(Dictionary<string, Dictionary<string, string>> merged)
        {
            string root = OverrideDir;
            if (!Directory.Exists(root)) return;
            foreach (string dir in Directory.GetDirectories(root))
            {
                string lang = Path.GetFileName(dir);
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    try
                    {
                        Merge(merged, lang, File.ReadAllText(file, Encoding.UTF8), file);
                        Jotunn.Logger.LogInfo($"[BlightedHeart] Translation override loaded: {lang}/{Path.GetFileName(file)}");
                    }
                    catch (Exception ex)
                    {
                        Jotunn.Logger.LogWarning($"[BlightedHeart] Translation override {file} skipped: {ex.Message}");
                    }
                }
            }
        }

        private static void Merge(Dictionary<string, Dictionary<string, string>> merged, string lang, string json, string source)
        {
            if (string.IsNullOrEmpty(lang) || !char.IsUpper(lang[0]))
            {
                Jotunn.Logger.LogWarning($"[BlightedHeart] {source}: '{lang}' is not a Valheim language name (e.g. German, Portuguese_Brazilian); skipped.");
                return;
            }
            JObject parsed = JObject.Parse(json);
            if (!merged.TryGetValue(lang, out var words)) merged[lang] = words = new Dictionary<string, string>();
            int unknown = 0;
            foreach (JProperty kv in parsed.Properties())
            {
                string key = kv.Name.TrimStart('$');
                if (kv.Value.Type != JTokenType.String) continue;
                string text = (string)kv.Value;
                if (text.Length == 0) continue;      // empty = "not translated yet": English shows
                if (!BlightedText.English.ContainsKey(key)) { unknown++; continue; }
                words[key] = text;
            }
            if (unknown > 0) Jotunn.Logger.LogWarning($"[BlightedHeart] {source}: {unknown} unknown key(s) ignored.");
        }

        // The current English source next to the overrides, for anyone writing a translation. It sits at the folder's top
        // level, where nothing is loaded from, and is rewritten only when the English changed.
        private static void WriteTemplate()
        {
            try
            {
                var sb = new StringBuilder("{\n");
                int i = 0;
                foreach (var kv in BlightedText.English)
                {
                    sb.Append("  \"").Append(kv.Key).Append("\": \"").Append(kv.Value.Replace("\\", "\\\\").Replace("\"", "\\\""))
                      .Append(++i < BlightedText.English.Count ? "\",\n" : "\"\n");
                }
                sb.Append("}\n");
                string path = Path.Combine(OverrideDir, TemplateFile);
                if (File.Exists(path) && File.ReadAllText(path, Encoding.UTF8) == sb.ToString()) return;
                Directory.CreateDirectory(OverrideDir);
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogDebug($"[BlightedHeart] Translation template not written (non-fatal): {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(MessageHud), nameof(MessageHud.ShowMessage))]
    public static class BlightedWireMessagePatch
    {
        // See BlightedText.WireToToken: English on the wire, the player's language on screen.
        public static void Prefix(ref string text)
        {
            if (text != null && BlightedText.WireToToken.TryGetValue(text, out string token)) text = token;
        }
    }
}
