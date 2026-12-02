using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using I2.Loc;
using Panik;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace CloverPit.Polish
{
    [DefaultExecutionOrder(20001)]
    public sealed partial class Locale : MonoBehaviour
    {
        private const string LanguageName = "Polish";
        private const string LanguageCode = "pl";
        private const int PolishIndex = 13;
        private const Translation.Language Polish = (Translation.Language)PolishIndex;
        private const string DlcBanner = "RU_Unholy_Fusion_DLC_Available_now";
        private const string PolishGlyphs = "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ";
        private static readonly char[] PolishLetters = PolishGlyphs.ToCharArray();
        private static readonly FieldInfo LanguageOrder = typeof(Translation).GetField(
            "_languagesInOrder", BindingFlags.NonPublic | BindingFlags.Static);

        private readonly Dictionary<string, TextureEdit> textures = new Dictionary<string, TextureEdit>();
        private readonly Dictionary<Texture2D, Texture2D> variants = new Dictionary<Texture2D, Texture2D>();
        private readonly Dictionary<RawImage, Texture> images = new Dictionary<RawImage, Texture>();
        private readonly List<MaterialBinding> materials = new List<MaterialBinding>();
        private readonly List<MatTextureSwitcher_Localizer> switchers = new List<MatTextureSwitcher_Localizer>();
        private readonly HashSet<TMP_FontAsset> fonts = new HashSet<TMP_FontAsset>();
        private readonly TextLayout layout = new TextLayout();
        private TMP_FontAsset fallback;
        private ChaosSticker chaos;
        private bool active;
        private int refreshFrame;
        private float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialize()
        {
            try
            {
                var terms = new Dictionary<string, string>();
                var edits = new List<TextureEdit>();
                using (Stream input = typeof(Locale).Assembly.GetManifestResourceStream("locale.gz"))
                using (var compressed = new GZipStream(input, CompressionMode.Decompress))
                using (var reader = new BinaryReader(compressed, Encoding.UTF8))
                {
                    if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "PL02")
                        throw new InvalidDataException("Invalid Polish locale payload.");
                    int count = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                        terms.Add(reader.ReadString(), reader.ReadString());
                    count = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                        edits.Add(new TextureEdit(reader));
                    if (reader.BaseStream.ReadByte() != -1)
                        throw new InvalidDataException("Unexpected Polish locale payload data.");
                }

                Register(terms);
                var host = new GameObject("CloverPit Polish");
                DontDestroyOnLoad(host);
                Locale locale = host.AddComponent<Locale>();
                foreach (TextureEdit edit in edits)
                    locale.textures.Add(edit.Name, edit);
                locale.fallback = LoadFont();
                locale.chaos = ChaosSticker.Load();
                Debug.Log("[CloverPit Polish] Registered " + terms.Count + " terms and " + edits.Count + " textures");
            }
            catch (Exception error)
            {
                Debug.LogError("[CloverPit Polish] " + error);
            }
        }

        private static void Register(Dictionary<string, string> terms)
        {
            LocalizationManager.UpdateSources();
            LanguageSourceData source = LocalizationManager.Sources.Single(item =>
                item.GetTermData("MENU_OPTION_SKIP", false) != null);
            foreach (string key in terms.Keys)
                if (source.GetTermData(key, false) == null)
                    throw new InvalidDataException("Unknown translation key " + key);
            if (LanguageOrder == null || Enum.IsDefined(typeof(Translation.Language), Polish))
                throw new InvalidOperationException("This game build uses a different language table.");
            if (source.GetLanguageIndexFromCode(LanguageCode, true, false) < 0)
                source.AddLanguage(LanguageName, LanguageCode);
            int index = source.GetLanguageIndexFromCode(LanguageCode, true, false);
            if (index < 0)
                throw new InvalidOperationException("Polish could not be registered.");
            foreach (var term in terms)
                source.GetTermData(term.Key, false).SetTranslation(index, term.Value, null);

            if (Translation.languagesI2Names.Length <= PolishIndex)
                Array.Resize(ref Translation.languagesI2Names, PolishIndex + 1);
            if (Translation.languageNamesTranslated.Length <= PolishIndex)
                Array.Resize(ref Translation.languageNamesTranslated, PolishIndex + 1);
            Translation.languagesI2Names[PolishIndex] = LanguageName;
            Translation.languageNamesTranslated[PolishIndex] = "Polski";
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            Translation.OnLanguageChanged += Refresh;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            Translation.OnLanguageChanged -= Refresh;
            Restore();
        }

        private void OnDestroy()
        {
            if (chaos != null)
                chaos.Release();
            if (fallback)
                Destroy(fallback);
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Master.instance && !Master.instance.ENGLISH_ONLY_BUILD)
            {
                var order = Translation.LanguagesInOrder;
                if (!order.Contains(Polish))
                {
                    var index = Math.Min(order.Length, order.Length > 1 && order[1] == Translation.Language.Ukraine ? 2 : 1);
                    order = order.Take(index).Concat(new[] { Polish }).Concat(order.Skip(index)).ToArray();
                    LanguageOrder.SetValue(null, order);
                }

                IntroScript intro = IntroScript.instance;
                if (intro && intro.gameObject.scene == scene)
                    ExpandButtons(intro, order.Length);
            }
            Refresh();
        }

        private static void ExpandButtons(IntroScript intro, int count)
        {
            var buttons = intro.languagesButtons;
            if (buttons == null || buttons.Length < 2 || buttons.Length >= count)
                return;
            int oldCount = buttons.Length;
            var template = buttons[oldCount - 1];
            Vector2 step = template.rectTransform.anchoredPosition - buttons[oldCount - 2].rectTransform.anchoredPosition;
            Vector2 position = template.rectTransform.anchoredPosition;
            Array.Resize(ref buttons, count);
            for (int i = oldCount; i < count; i++)
            {
                position += step;
                var button = Instantiate(template, template.transform.parent, false);
                button.rectTransform.anchoredPosition = position;
                buttons[i] = button;
            }
            intro.languagesButtons = buttons;
        }

        private void Refresh()
        {
            if (active && LocalizationManager.CurrentLanguageCode != LanguageCode)
                Restore();
            refreshFrame = Time.frameCount + 1;
            nextScan = 0f;
        }

        private void LateUpdate()
        {
            if (LocalizationManager.CurrentLanguageCode != LanguageCode)
            {
                if (active)
                    Restore();
                return;
            }
            if (Time.frameCount < refreshFrame)
                return;
            active = true;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.75f;
                Localize();
                if (chaos != null)
                    chaos.Apply();
            }

            var menu = MainMenuScript.instance;
            if (menu && menu.adDLC_RawImage && menu.adDlcTextures != null)
                BindImage(menu.adDLC_RawImage, Variant(menu.adDlcTextures.FirstOrDefault(item => item && item.name == DlcBanner)));
            layout.Update();
        }

        private void Localize()
        {
            materials.RemoveAll(item => !item.Material);
            switchers.RemoveAll(item => !item);
            foreach (MatTextureSwitcher_Localizer switcher in Resources.FindObjectsOfTypeAll<MatTextureSwitcher_Localizer>())
            {
                if (!switcher.sharedMat)
                    continue;
                Texture2D variant = Variant(switcher.textureRussian);
                if (!variant)
                    continue;
                if (!switchers.Contains(switcher))
                    switchers.Add(switcher);
                switcher.sharedMat.mainTexture = variant;
            }
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                foreach (int property in material.GetTexturePropertyNameIDs())
                {
                    Texture original = material.GetTexture(property);
                    Texture2D variant = Variant(original);
                    if (!variant)
                        continue;
                    materials.Add(new MaterialBinding(material, property, original, variant));
                    material.SetTexture(property, variant);
                }
            }
            foreach (RawImage image in Resources.FindObjectsOfTypeAll<RawImage>())
                BindImage(image, Variant(image.texture));
            if (fallback)
                ExtendFonts();
            layout.RefreshPosters();
        }

        private void ExtendFonts()
        {
            TMP_Text[] labels = Resources.FindObjectsOfTypeAll<TMP_Text>();
            var updated = new HashSet<TMP_FontAsset>();
            foreach (TMP_Text label in labels)
            {
                var font = label.font;
                if (!font || !label.gameObject.scene.IsValid() ||
                    (font.name != "FontMain" && font.name != "FontMain Cyrillic") || !fonts.Add(font))
                    continue;
                if (font.fallbackFontAssetTable == null)
                    font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (font.name == "FontMain")
                    fallback.normalSpacingOffset = font.normalSpacingOffset + 3f;
                font.fallbackFontAssetTable.Insert(0, fallback);
                updated.Add(font);
            }
            if (updated.Count == 0)
                return;
            TMP_ResourceManager.ClearFontAssetGlyphCache();
            foreach (TMP_Text label in labels)
                if (label && label.isActiveAndEnabled && updated.Contains(label.font) &&
                    !string.IsNullOrEmpty(label.text) && label.text.IndexOfAny(PolishLetters) >= 0)
                    label.SetAllDirty();
        }

        private static TMP_FontAsset LoadFont()
        {
            string path = Path.Combine(Application.dataPath, "CloverPit-PL-BebasNeue.ttf");
            if (!File.Exists(path))
                return null;

            var font = TMP_FontAsset.CreateFontAsset(path, 0, 32, 16, GlyphRenderMode.SDFAA, 512, 512);
            if (!font || !font.TryAddCharacters(PolishGlyphs))
            {
                if (font)
                    Destroy(font);
                Debug.LogWarning("[CloverPit Polish] Could not prepare the Polish Bebas Neue glyphs.");
                return null;
            }
            font.name = "CloverPit Polish Bebas Neue";
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            return font;
        }

        private Texture2D Variant(Texture original)
        {
            var texture = original as Texture2D;
            TextureEdit edit;
            if (!texture || !textures.TryGetValue(texture.name, out edit))
                return null;
            Texture2D variant;
            if (!variants.TryGetValue(texture, out variant))
            {
                variant = edit.CreateVariant(texture);
                variants.Add(texture, variant);
            }
            return variant;
        }

        private void BindImage(RawImage image, Texture2D texture)
        {
            if (!texture || image.texture == texture)
                return;
            if (!images.ContainsKey(image))
                images.Add(image, image.texture);
            image.texture = texture;
        }

        private void Restore()
        {
            if (chaos != null)
                chaos.Restore();
            layout.Restore();
            for (int i = materials.Count - 1; i >= 0; i--)
            {
                var binding = materials[i];
                if (binding.Material && binding.Material.HasProperty(binding.Property) &&
                    binding.Material.GetTexture(binding.Property) == binding.Polish)
                    binding.Material.SetTexture(binding.Property, binding.Original);
            }
            materials.Clear();
            foreach (var image in images)
                if (image.Key && image.Key.texture is Texture2D && variants.ContainsValue((Texture2D)image.Key.texture))
                    image.Key.texture = image.Value;
            images.Clear();
            foreach (var switcher in switchers)
                if (switcher)
                    switcher.Refresh();
            switchers.Clear();
            foreach (var texture in variants.Values)
                if (texture)
                    Destroy(texture);
            variants.Clear();
            foreach (var font in fonts)
                if (font && font.fallbackFontAssetTable != null)
                    font.fallbackFontAssetTable.Remove(fallback);
            if (fonts.Count != 0)
                TMP_ResourceManager.ClearFontAssetGlyphCache();
            fonts.Clear();
            active = false;
        }
    }
}
