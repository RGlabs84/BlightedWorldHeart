// Phase L (9L, 1.2.3): BlightedHeart's strings in every shipped language, in the live game.
// The expected text is read from the repo's Translations/<Language>/blightedheart.json (BH_AUTOTEST_TRANSLATIONS), so a
// wrong word in a file is the file's fault and a wrong word on screen is the code's. The language is switched the way the
// game's own settings do it (Localization.SetLanguage: clear, load the vanilla CSV, Jotunn adds English and then the
// language on top), and put back at the end.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlightedHeart;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BHAutoTest
{
    public partial class AutoTest
    {
        static readonly string[] Langs9L = { "English", "German", "French", "Spanish", "Portuguese_Brazilian", "Russian", "Polish", "Chinese", "Korean", "Japanese" };
        static readonly HashSet<string> ShotLangs = new HashSet<string> { "German", "French", "Russian", "Chinese", "Japanese", "Korean" };
        const string ItemWeapon = "BlightedBlackForest_SwordBronze_Serpent";
        const string ItemArmor = "BlightedMeadows_ArmorLeatherChest_Bastion";

        // Control and other invisible characters spelled out (the result log turns \r \n \t into spaces).
        static string Esc(string s) => string.Concat((s ?? "").Select(c => char.IsControl(c) || (char.IsWhiteSpace(c) && c != ' ') || (c >= '​' && c <= '‏') || c == '﻿' ? $"\\u{(int)c:X4}" : c.ToString()));

        // Valheim shows a token it cannot translate as "[token_name]"; a bracket alone is fine (the Korean suffixes are "[뱀]").
        static bool MissingToken(string s) => System.Text.RegularExpressions.Regex.IsMatch(s ?? "", @"\[[A-Za-z0-9_]+\]");

        IEnumerator PhaseL()
        {
            ResetPlayer();
            Player p = Player.m_localPlayer;
            Localization loc = Localization.instance;
            string original = loc.GetSelectedLanguage();

            // ---- the expected words, from the files the DLL embeds
            string dir = Environment.GetEnvironmentVariable("BH_AUTOTEST_TRANSLATIONS");
            var expect = new Dictionary<string, Dictionary<string, string>>();
            foreach (string lang in Langs9L)
            {
                string f = dir != null ? Path.Combine(Path.Combine(dir, lang), "blightedheart.json") : null;
                if (f == null || !File.Exists(f)) continue;
                expect[lang] = JObject.Parse(File.ReadAllText(f)).Properties().ToDictionary(x => x.Name, x => (string)x.Value);
            }
            Check(expect.Count == Langs9L.Length, "9L: expected words read", $"{expect.Count} of {Langs9L.Length} language files from {dir ?? "(BH_AUTOTEST_TRANSLATIONS not set)"}");
            if (expect.Count == 0) yield break;

            // ---- what the mod loaded at start (the runner adds a Swedish override and a broken French file)
            var loaded = BlightedLocalization.Loaded;
            Check(Langs9L.All(l => loaded.TryGetValue(l, out int n) && n == BlightedText.English.Count),
                "9L: all ten languages loaded, every key", string.Join(", ", loaded.Select(kv => $"{kv.Key} {kv.Value}")) + $" (of {BlightedText.English.Count})");
            Check(loaded.TryGetValue("Swedish", out int sw) && sw == 1, "9L: a player's override folder adds a language", $"Swedish: {(loaded.ContainsKey("Swedish") ? sw.ToString() : "not loaded")} key(s), want 1 (the unknown key in the same file is ignored)");
            string bep = "";
            try
            {
                using (var fs = new FileStream(Path.Combine(BepInEx.Paths.BepInExRootPath, "LogOutput.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(fs)) bep = r.ReadToEnd();
            }
            catch (Exception e) { Log("LogOutput.log not read: " + e.Message); }
            Check(bep.Contains("broken.json skipped") && !bep.Split('\n').Any(l => l.Contains("broken.json") && (l.Contains("[Error") || l.Contains("[Fatal"))),
                "9L: a broken translation file is skipped with a warning, never an error", bep.Contains("broken.json skipped") ? "warning logged" : "no 'broken.json skipped' line in LogOutput.log");

            // ---- a live Heart (its health bar) and a Sub-Boss on its second bar; neither fights
            GameObject heartPrefab = ZNetScene.instance.GetPrefab("BlightedWorldHeart");
            GameObject heart = null, sb = null;
            BlightedWorldHeartAI ai = null;
            if (heartPrefab != null)
            {
                Vector3 at = OnGround(Origin + Fwd * 12f);
                heart = UnityEngine.Object.Instantiate(heartPrefab, at, Quaternion.identity);
                ai = heart.GetComponent<BlightedWorldHeartAI>();
                ai.Initialize(Heightmap.Biome.BlackForest);
                ai.enabled = false;                                  // no waves while the words change
                // the Barkbound Husk: the longest translated name ("Rindengebundene Hülle der Verseuchung"), on the 250 px bar
                sb = Spawn(BlightedSubBosses.BarkboundHusk.Id,OnGround(Origin + Fwd * 12f + Vector3.right * 6f), Quaternion.identity);
                var sbc = sb != null ? sb.GetComponent<Character>() : null;
                if (sbc != null)
                {
                    var sai = sb.GetComponent<BaseAI>(); if (sai != null) sai.enabled = false;
                    ai.m_subBoss1 = sbc;
                }
            }
            yield return Sec(2f);
            BlightedUIManager ui = BlightedUIManager.Instance;

            // ---- every language
            foreach (string lang in Langs9L)
            {
                loc.SetLanguage(lang);
                yield return null;
                yield return Sec(0.3f);
                Dictionary<string, string> want = expect.TryGetValue(lang, out var w) ? w : new Dictionary<string, string>();
                string W(string key) => want.TryGetValue(key, out string v) && !string.IsNullOrEmpty(v) ? v : BlightedText.English[key];
                var bad = new List<string>();
                int n = 0;

                foreach (string key in BlightedText.English.Keys)
                {
                    n++;
                    string got = loc.Localize("$" + key);
                    if (got != W(key)) bad.Add($"{key}='{got}' want '{W(key)}'");
                }

                // an item name is three translated words around the vanilla base name
                string ItemName(string prefab, out string desc)
                {
                    var shared = ObjectDB.instance.GetItemPrefab(prefab)?.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
                    desc = shared != null ? loc.Localize(shared.m_description) : "";
                    return shared != null ? loc.Localize(shared.m_name) : "(no item " + prefab + ")";
                }
                n++;
                string weapon = ItemName(ItemWeapon, out string wdesc);
                string wantWeapon = $"{W("bwh_item_blighted")} {loc.Localize("$item_sword_bronze")} {W("bwh_suffix_serpent")}";
                if (weapon != wantWeapon || MissingToken(weapon)) bad.Add($"weapon '{Esc(weapon)}' want '{Esc(wantWeapon)}'");
                n++;
                if (!wdesc.StartsWith($"<color=yellow>{W("bwh_effect_weapon_serpent")}</color>\n") || wdesc.Contains("[")) bad.Add($"weapon description '{wdesc}'");
                n++;
                string armor = ItemName(ItemArmor, out string adesc);
                string wantArmor = $"{W("bwh_item_blighted")} {loc.Localize("$item_chest_leather")} {W("bwh_suffix_bastion")}";
                if (armor != wantArmor || MissingToken(armor)) bad.Add($"armor '{Esc(armor)}' want '{Esc(wantArmor)}'");
                n++;
                if (!adesc.Contains(W("bwh_effect_armor_bastion"))) bad.Add($"armor description '{adesc}'");

                n++;
                string sbName = loc.Localize(ZNetScene.instance.GetPrefab(BlightedSubBosses.Gorgemaw.Id)?.GetComponent<Character>()?.m_name ?? "?");
                if (sbName != W("bwh_subboss_gorgemaw")) bad.Add($"Sub-Boss '{sbName}'");

                n++;
                string troll = loc.Localize("$enemy_troll");
                string vanillaBar = BlightedText.L(BlightedText.HudBlighted, troll);
                if (vanillaBar != W("bwh_hud_blighted").Replace("$1", troll)) bad.Add($"vanilla Sub-Boss bar '{vanillaBar}'");

                n++;
                string egg = loc.Localize("$item_dragonegg");
                string need = BlightedText.L(BlightedText.MsgNeedOffering, "3", egg);
                if (need != W("bwh_msg_need_offering").Replace("$1", "3").Replace("$2", egg)) bad.Add($"need-offering '{need}'");

                // the English a 1.2.2 peer sends is shown in this player's language
                n++;
                MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, BlightedText.Wire(BlightedText.MsgPurified));
                string centre = MessageHud.instance.m_messageCenterText != null ? MessageHud.instance.m_messageCenterText.text : "(no centre text)";
                if (centre != W("bwh_msg_purified")) bad.Add($"wire message shown as '{centre}'");

                // the health bars, as drawn
                yield return null;
                yield return null;
                if (ui != null && ai != null)
                {
                    n++;
                    string bar = ui._mainBossName != null ? ui._mainBossName.text : "(no bar)";
                    if (bar != W("bwh_heart_name")) bad.Add($"Heart bar '{bar}'");
                    n++;
                    string sbBar = ui._subBoss1Name != null && ui._subBoss1Name.gameObject.activeInHierarchy ? ui._subBoss1Name.text : "(no Sub-Boss bar)";
                    string wantSb = W("bwh_hud_blighted").Replace("$1", W("bwh_subboss_barkboundhusk"));
                    if (sbBar != wantSb) bad.Add($"Sub-Boss bar '{sbBar}' want '{wantSb}'");

                    // each name fits its bar: one line, nothing cut (best fit may shrink it, never below its minimum)
                    var fits = new List<string>();
                    foreach (var (t, label) in new[] { (ui._mainBossName, "Heart"), (ui._subBoss1Name, "Sub-Boss") })
                    {
                        if (t == null) continue;
                        n++;
                        TextGenerator g = t.cachedTextGenerator;
                        int letters = t.text.Count(c => !char.IsWhiteSpace(c));
                        // the generator works in SCREEN pixels (canvas scale 0.667 at 1280 x 720): back to the Text's own units
                        float scale = t.canvas != null && t.canvas.scaleFactor > 0f ? t.canvas.scaleFactor : 1f;
                        float used = g.fontSizeUsedForBestFit / scale;
                        fits.Add($"{label} {used:0.#}/{t.fontSize} (screen {g.fontSizeUsedForBestFit}px) {g.lineCount} line(s) {g.characterCountVisible} visible");
                        if (g.lineCount != 1 || g.characterCountVisible < letters || used < t.resizeTextMinSize - 0.6f)
                            bad.Add($"{label} bar text does not fit: '{t.text}' {fits[fits.Count - 1]} ({letters} letters)");
                    }
                    Result("INFO", $"9L {lang}: bar text size", string.Join("; ", fits));

                    // legacy UI Text: does the font the bar borrowed from the HUD hold every glyph? (a dynamic font may
                    // still fall back to an OS font; the screenshot is the judge)
                    Font font = ui._mainBossName != null ? ui._mainBossName.font : null;
                    string missing = font == null ? "?" : new string((bar + sbBar).Where(c => !char.IsWhiteSpace(c) && !font.HasCharacter(c)).Distinct().ToArray());
                    Result(missing.Length == 0 ? "INFO" : "WARN", $"9L {lang}: health-bar font glyphs",
                        missing.Length == 0 ? $"'{font?.name}' holds all {bar.Length + sbBar.Length} characters" : $"'{font?.name}' lacks {missing.Length}: {missing} (dynamic: {font?.dynamic}); see the screenshot");
                }

                Check(bad.Count == 0, $"9L {lang}: every string in {lang}", bad.Count == 0 ? $"{n} of {n} strings as the file says (weapon '{weapon}', bar '{(ui != null ? ui._mainBossName?.text : "")}')" : $"{bad.Count} of {n} wrong: " + string.Join(" || ", bad.Take(6)));

                if (ShotLangs.Contains(lang) && heart != null)
                {
                    p.Message(MessageHud.MessageType.Center, BlightedText.MsgAwakens);
                    yield return Sec(0.5f);
                    yield return Shot($"L_{lang}_bars_and_message", heart.transform.position + Vector3.up * 1.5f, keepHud: true);
                }
            }

            // ---- a key a language lacks shows in English (the Swedish override holds one key only)
            loc.SetLanguage("Swedish");
            yield return null;
            string svHeart = loc.Localize(BlightedText.HeartName), svWave = loc.Localize(BlightedText.MsgWave);
            Check(svHeart == "Fördärvat världshjärta" && svWave == BlightedText.English["bwh_msg_wave"],
                "9L: a missing key falls back to English", $"Swedish heart '{svHeart}' (from the override), wave message '{svWave}' (English)");

            // ---- the 1.2.2 name of an item still counts as known: no second "New item" popup
            GameObject wp = ObjectDB.instance.GetItemPrefab(ItemWeapon);
            if (wp != null && MessageHud.instance != null)
            {
                var item = wp.GetComponent<ItemDrop>().m_itemData.Clone();
                item.m_dropPrefab = wp;
                string now = item.m_shared.m_name, legacy = BlightedItemsManager.LegacyName(ItemWeapon);
                p.m_knownMaterial.Remove(now);
                p.m_knownMaterial.Remove(legacy);
                p.m_knownMaterial.Add(legacy);
                // only this item's "New item" popup counts: AddKnownItem also runs UpdateKnownRecipesList, which may unlock an
                // unrelated vanilla recipe (the first run: "$msg_newrecipe: Club", through the sword's materials)
                string shown = loc.Localize(now);
                int ItemPopups() => MessageHud.instance.m_unlockMsgQueue.Count(u => u.m_description == shown);
                string Queue() => string.Join(", ", MessageHud.instance.m_unlockMsgQueue.Select(u => $"{u.m_topic}: {u.m_description}"));
                MessageHud.instance.m_unlockMsgQueue.Clear();
                p.AddKnownItem(item);
                int popups = ItemPopups();
                string q1 = Queue();
                bool known = p.m_knownMaterial.Contains(now);
                // control: unknown under both names, so the popup must come
                MessageHud.instance.m_unlockMsgQueue.Clear();
                p.m_knownMaterial.Remove(now);
                p.m_knownMaterial.Remove(legacy);
                p.AddKnownItem(item);
                int control = ItemPopups();
                string q2 = Queue();
                MessageHud.instance.m_unlockMsgQueue.Clear();
                Check(popups == 0 && known && control == 1, "9L: an item known by its 1.2.2 name stays known",
                    $"legacy '{legacy}' -> '{now}': {popups} popup(s) for it [{q1}], known {known}; control (never known): {control} for it, want 1 [{q2}]");
            }

            // ---- back as it was
            loc.SetLanguage(original);
            Check(loc.GetSelectedLanguage() == original && loc.Localize(BlightedText.HeartName) == W0(original),
                "9L: language put back", $"{loc.GetSelectedLanguage()}, heart '{loc.Localize(BlightedText.HeartName)}'");
            Remove(sb);
            Remove(heart);
            yield return Sec(1f);

            string W0(string lang) => expect.TryGetValue(lang, out var d) && d.TryGetValue("bwh_heart_name", out string v) && !string.IsNullOrEmpty(v) ? v : BlightedText.English["bwh_heart_name"];
        }
    }
}
