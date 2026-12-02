using System;
using System.Collections;
using System.Collections.Generic;
using Match3Workshop.Core;
using Match3Workshop.Presentation;
using UnityEngine;

namespace Match3Workshop.Unity
{
    public sealed class Match3View : MonoBehaviour
    {
        private const float CanvasWidth = 1100, CanvasHeight = 920, Step = 70;
        private static readonly Rect BoardRect = new Rect(60, 238, 600, 600);
        private static readonly Color Background = new Color32(9, 22, 29, 255);
        private static readonly Color Panel = new Color32(18, 38, 44, 248);
        private static readonly Color Muted = new Color32(174, 193, 187, 255);
        private static readonly Color Mint = new Color32(229, 198, 136, 255);
        private Match3Game game;
        private TileKind[,] shownBoard;
        private Cell? selected;
        private Cell hintFrom, hintTo;
        private bool busy, hintVisible;
        private int seed, shownCollected, shownMoves;
        private float animationProgress, hintUntil, lastInteraction, endTime, progressFill;
        private string message;
        private FrameKind animationKind;
        private List<GemMotion> motions;
        private Texture2D[] gems;
        private Texture2D circle, backdrop;
        private GUIStyle title, eyebrow, body, small, number, centered, buttonText;
        private Font displayFont;
        private GardenAudio audioFeedback;
        private int levelIndex, unlocked, shownScore, bestScore, combo;
        private bool settingsOpen, reducedMotion, resultSaved, ownsBackdrop;
        private Cell keyboardCell = new Cell(0, 7);
        private Cell? dragOrigin;
        private Vector2 dragStart;
        private bool keyboardVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGameExists()
        {
            if (UnityEngine.Object.FindFirstObjectByType<Match3View>() == null)
                new GameObject("Match3 Workshop").AddComponent<Match3View>();
        }

        private void Awake()
        {
            if (Camera.main == null)
            {
                GameObject cameraObject = new GameObject("Match3 Camera", typeof(Camera));
                cameraObject.tag = "MainCamera";
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Background;
                camera.cullingMask = 0;
            }
            CreateArtwork();
            audioFeedback = gameObject.AddComponent<GardenAudio>();
            audioFeedback.Muted = PlayerPrefs.GetInt("Garden.Muted", 0) == 1;
            reducedMotion = PlayerPrefs.GetInt("Garden.ReducedMotion", 0) == 1;
            unlocked = Mathf.Clamp(PlayerPrefs.GetInt("Garden.Unlocked", 0), 0, Campaign.Count - 1);
            levelIndex = unlocked;
            displayFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "DejaVu Serif", "Liberation Serif" }, 48);
            seed = Environment.TickCount;
            Restart();
        }

        private void CreateArtwork()
        {
            gems = new Texture2D[5];
            for (int kind = 0; kind < gems.Length; kind++)
            {
                const int size = 96;
                byte[] bytes = GemArt.Render(kind, size);
                Color32[] pixels = new Color32[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    int i = (y * size + x) * 4;
                    pixels[(size - 1 - y) * size + x] = new Color32(bytes[i], bytes[i + 1], bytes[i + 2], bytes[i + 3]);
                }
                gems[kind] = Texture(size, size, pixels, "Procedural gem " + kind);
            }
            Color32[] mask = new Color32[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32));
                mask[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(32 - distance));
            }
            circle = Texture(64, 64, mask, "Rounded mask");
            Color32[] background = new Color32[128 * 128];
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float glow = Mathf.Exp(-((x - 28) * (x - 28) + (y - 93) * (y - 93)) / 5000f);
                background[y * 128 + x] = Color.Lerp(Background, new Color32(28, 57, 73, 255), glow * .72f);
            }
            backdrop = Resources.Load<Texture2D>("GardenBackdrop");
            if (backdrop == null) { backdrop = Texture(128, 128, background, "Garden backdrop"); ownsBackdrop = true; }
        }

        private static Texture2D Texture(int width, int height, Color32[] pixels, string textureName)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = textureName;
            texture.hideFlags = HideFlags.DontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (gems != null) foreach (Texture2D gem in gems) if (gem != null) Destroy(gem);
            if (circle != null) Destroy(circle);
            if (backdrop != null && ownsBackdrop) Destroy(backdrop);
            if (displayFont != null) Destroy(displayFont);
        }

        private void Restart()
        {
            StopAllCoroutines();
            unchecked { seed++; }
            game = new Match3Game(seed, Campaign.Level(levelIndex));
            shownBoard = game.Snapshot();
            shownCollected = 0; shownMoves = game.MovesLeft; progressFill = 0;
            selected = null; motions = null; busy = false; hintVisible = false;
            dragOrigin = null; settingsOpen = false; resultSaved = false; combo = 0; shownScore = 0;
            bestScore = PlayerPrefs.GetInt("Garden.Best." + levelIndex, 0);
            lastInteraction = Time.unscaledTime;
            message = "Bir kristale, ardından yanındaki kristale tıkla.";
        }

        private void Update()
        {
            if (game == null) return;
            float targetFill = Mathf.Clamp01(shownCollected / (float)game.Level.TargetCount);
            progressFill = reducedMotion ? targetFill : Mathf.MoveTowards(progressFill, targetFill, Time.unscaledDeltaTime * 1.6f);
            if (hintVisible && Time.unscaledTime > hintUntil) hintVisible = false;
            if (!settingsOpen && !busy && game.Status == GameStatus.Playing && Time.unscaledTime - lastInteraction > 9) ShowHint(false);
        }

        private void ShowHint(bool requested)
        {
            if (busy || settingsOpen || game.Status != GameStatus.Playing) return;
            hintVisible = BoardRules.TryFindLegalMove(shownBoard, out hintFrom, out hintTo);
            hintUntil = Time.unscaledTime + 3;
            lastInteraction = Time.unscaledTime;
            if (requested) message = "Parlayan iki kristali değiştir. İpucu hamle harcamaz.";
        }

        private void Select(Cell cell)
        {
            if (busy || settingsOpen || game.Status != GameStatus.Playing) return;
            audioFeedback.Play(0);
            lastInteraction = Time.unscaledTime; hintVisible = false;
            if (!selected.HasValue) { selected = cell; return; }
            if (selected.Value.Equals(cell)) { selected = null; return; }
            if (!BoardRules.AreAdjacent(selected.Value, cell)) { selected = cell; return; }
            Cell from = selected.Value;
            selected = null;
            StartCoroutine(PlayMove(game.TryMove(from, cell), from, cell));
        }

        private IEnumerator PlayMove(MoveResult result, Cell from, Cell to)
        {
            busy = true;
            foreach (BoardFrame frame in result.Frames)
            {
                motions = BoardAnimation.Build(shownBoard, frame, from, to);
                animationKind = frame.Kind;
                shownCollected = frame.Collected; shownMoves = frame.MovesLeft; shownScore = frame.Score;
                float duration = .23f;
                switch (frame.Kind)
                {
                    case FrameKind.Swap: message = "Güzel bir eşleşme arıyoruz..."; break;
                    case FrameKind.Rollback: message = "Eşleşme yok; hamlen hâlâ sende."; break;
                    case FrameKind.Clear:
                        combo = frame.Cascade;
                        message = frame.ActivatedLines > 0 ? "Çizgi patlaması!  " + frame.ActivatedLines + " özel kristal tetiklendi."
                            : frame.Cascade > 1 ? "Zincir x" + frame.Cascade + "  ·  Puan çarpanın büyüyor!" : "Eşleşme! Dörtlü eşleştir, çizgi kristali üret.";
                        audioFeedback.Play(frame.ActivatedLines > 0 ? 2 : 1, frame.Cascade);
                        duration = .28f; break;
                    case FrameKind.Drop: message = "Kristaller yerini buluyor..."; duration = .30f; break;
                    case FrameKind.Refill: message = "Bahçeye yeni renkler geliyor..."; duration = .38f; break;
                    case FrameKind.Refresh: message = "Hamle kalmadı; tahta ücretsiz yenilendi."; duration = .48f; break;
                }
                float elapsed = 0;
                if (reducedMotion) duration = .06f;
                animationProgress = 0;
                while (elapsed < duration)
                {
                    yield return null;
                    if (settingsOpen) continue;
                    elapsed += Time.unscaledDeltaTime;
                    animationProgress = Mathf.Clamp01(elapsed / duration);
                }
                shownBoard = frame.Tiles;
            }
            motions = null; shownBoard = game.Snapshot();
            shownCollected = game.Collected; shownMoves = game.MovesLeft; shownScore = game.Score;
            busy = false; lastInteraction = Time.unscaledTime; endTime = Time.unscaledTime;
            if (game.Status == GameStatus.Won) { message = "Bahçe ışıldıyor. Hedef tamamlandı!"; audioFeedback.Play(3); }
            else if (game.Status == GameStatus.Lost) { message = "Bir sonraki bahçede yeniden deneyelim."; audioFeedback.Play(4); }
            else if (result.Accepted && result.Frames[result.Frames.Count - 1].Kind != FrameKind.Refresh) message = "Sıradaki zinciri sen başlat.";
            if (game.Status != GameStatus.Playing) SaveResult();
        }

        private void SaveResult()
        {
            if (resultSaved) return;
            resultSaved = true;
            bestScore = Math.Max(bestScore, game.Score);
            PlayerPrefs.SetInt("Garden.Best." + levelIndex, bestScore);
            if (game.Status == GameStatus.Won)
            {
                unlocked = Math.Max(unlocked, Math.Min(Campaign.Count - 1, levelIndex + 1));
                PlayerPrefs.SetInt("Garden.Unlocked", unlocked);
                PlayerPrefs.SetInt("Garden.Stars." + levelIndex, Math.Max(game.Stars, PlayerPrefs.GetInt("Garden.Stars." + levelIndex, 0)));
            }
            PlayerPrefs.Save();
        }

        private void Styles()
        {
            if (title != null) return;
            title = Text(47, new Color32(244, 235, 214, 255));
            title.font = displayFont;
            eyebrow = Text(12, Mint, FontStyle.Bold);
            body = Text(19, Color.white);
            small = Text(15, Muted);
            number = Text(53, Color.white, FontStyle.Bold);
            centered = Text(28, Color.white, FontStyle.Bold); centered.alignment = TextAnchor.MiddleCenter;
            buttonText = Text(17, Background, FontStyle.Bold); buttonText.alignment = TextAnchor.MiddleCenter;
        }

        private static GUIStyle Text(int size, Color color, FontStyle weight = FontStyle.Normal)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            SetTextColor(style, color);
            return style;
        }

        // A label can enter hover/active/focus states too. Keep text contrast
        // independent of Unity's editor skin in every state, including toggled ones.
        private static void SetTextColor(GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.onNormal.textColor = color;
            style.onHover.textColor = color;
            style.onActive.textColor = color;
            style.onFocused.textColor = color;
        }

        private static void Image(Rect rect, Texture2D texture, Color tint)
        {
            Color previous = GUI.color; GUI.color = tint;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        private static void Fill(Rect rect, Color color) { Image(rect, Texture2D.whiteTexture, color); }

        private void Rounded(Rect rect, Color color, float radius = 16)
        {
            radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) / 2);
            if (rect.width <= 0 || rect.height <= 0) return;
            Fill(new Rect(rect.x + radius, rect.y, rect.width - radius * 2, rect.height), color);
            Fill(new Rect(rect.x, rect.y + radius, radius, rect.height - radius * 2), color);
            Fill(new Rect(rect.xMax - radius, rect.y + radius, radius, rect.height - radius * 2), color);
            Color old = GUI.color; GUI.color = color;
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, radius, radius), circle, new Rect(0, .5f, .5f, .5f));
            GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - radius, rect.y, radius, radius), circle, new Rect(.5f, .5f, .5f, .5f));
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.yMax - radius, radius, radius), circle, new Rect(0, 0, .5f, .5f));
            GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - radius, rect.yMax - radius, radius, radius), circle, new Rect(.5f, 0, .5f, .5f));
            GUI.color = old;
        }

        private bool Button(Rect rect, string label, bool primary, bool enabled = true)
        {
            bool hover = enabled && GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color color = primary ? Mint : new Color32(40, 59, 80, 255);
            if (hover) color = Color.Lerp(color, Color.white, .12f);
            if (!enabled) color = Color.Lerp(color, Panel, .65f);
            Rounded(new Rect(rect.x, rect.y + 4, rect.width, rect.height), new Color(0, 0, 0, .18f), 12);
            Rounded(rect, color, 12);
            SetTextColor(buttonText, primary ? Background : enabled ? Color.white : Muted);
            GUI.Label(rect, label, buttonText);
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void Gem(Rect rect, TileKind kind, float alpha = 1)
        {
            int color = (int)BoardRules.ColorOf(kind);
            Image(new Rect(rect.x + 1, rect.y + 5, rect.width, rect.height), gems[color], new Color(0, 0, 0, alpha * .28f));
            Image(rect, gems[color], new Color(1, 1, 1, alpha));
            if (BoardRules.IsSpecial(kind))
            {
                Color stripe = new Color(1, .95f, .75f, alpha);
                for (int i = -1; i <= 1; i++)
                {
                    Rect line = BoardRules.IsRow(kind)
                        ? new Rect(rect.x + rect.width * .22f, rect.center.y + i * rect.height * .10f, rect.width * .56f, 2)
                        : new Rect(rect.center.x + i * rect.width * .10f, rect.y + rect.height * .22f, 2, rect.height * .56f);
                    Fill(line, stripe);
                }
            }
        }

        private static Rect GemRect(float x, float y) { return new Rect(24 + x * Step, 24 + (7 - y) * Step, 62, 62); }

        private void DrawBoard()
        {
            Rounded(new Rect(BoardRect.x, BoardRect.y + 10, BoardRect.width, BoardRect.height), new Color(0, 0, 0, .22f), 24);
            Rounded(BoardRect, new Color32(51, 75, 91, 255), 24);
            Rounded(new Rect(BoardRect.x + 2, BoardRect.y + 2, 596, 596), Panel, 22);
            GUI.BeginGroup(BoardRect);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                Cell cell = new Cell(x, y);
                Rect rect = GemRect(x, y);
                bool active = (selected.HasValue && selected.Value.Equals(cell)) || (keyboardVisible && keyboardCell.Equals(cell));
                bool hint = hintVisible && (hintFrom.Equals(cell) || hintTo.Equals(cell));
                if (active || hint)
                {
                    float pulse = reducedMotion ? .65f : .55f + Mathf.Sin(Time.unscaledTime * 5) * .2f;
                    Rounded(new Rect(rect.x - 3, rect.y - 3, 68, 68), new Color(Mint.r, Mint.g, Mint.b, active ? .85f : pulse), 15);
                }
                bool hover = !busy && game.Status == GameStatus.Playing && rect.Contains(Event.current.mousePosition);
                Rounded(rect, hover ? new Color32(41, 62, 82, 255) : (x + y) % 2 == 0 ? new Color32(27, 43, 63, 255) : new Color32(30, 47, 67, 255), 12);
                if ((motions == null || reducedMotion) && shownBoard[x, y] != TileKind.Empty)
                {
                    Rect gem = rect;
                    if (active && !reducedMotion) gem.y += Mathf.Sin(Time.unscaledTime * 5) * 2 - 3;
                    Gem(gem, shownBoard[x, y]);
                }
            }
            if (motions != null && !reducedMotion) DrawMotion();
            BoardInput();
            GUI.EndGroup();
        }

        private void BoardInput()
        {
            if (settingsOpen || busy || game.Status != GameStatus.Playing) return;
            Event e = Event.current;
            if (e.type != EventType.MouseDown && e.type != EventType.MouseUp) return;
            if (e.button != 0) return;
            Vector2 point = e.mousePosition;
            Cell hit = new Cell(Mathf.FloorToInt((point.x - 24) / Step), 7 - Mathf.FloorToInt((point.y - 24) / Step));
            bool inside = BoardRules.Contains(shownBoard, hit) && GemRect(hit.X, hit.Y).Contains(point);
            if (e.type == EventType.MouseDown && inside)
            {
                dragOrigin = hit; dragStart = point; keyboardVisible = false; e.Use();
            }
            else if (e.type == EventType.MouseUp && dragOrigin.HasValue)
            {
                Cell origin = dragOrigin.Value; dragOrigin = null;
                Vector2 delta = point - dragStart;
                if (delta.magnitude > 20)
                {
                    Cell destination = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                        ? new Cell(origin.X + (delta.x > 0 ? 1 : -1), origin.Y)
                        : new Cell(origin.X, origin.Y + (delta.y < 0 ? 1 : -1));
                    if (BoardRules.Contains(shownBoard, destination)) { selected = origin; Select(destination); }
                }
                else if (inside) Select(hit);
                e.Use();
            }
        }

        private void DrawMotion()
        {
            float p = animationProgress;
            bool falling = animationKind == FrameKind.Drop || animationKind == FrameKind.Refill || animationKind == FrameKind.Refresh;
            float eased = falling ? 1 - Mathf.Pow(1 - p, 3) : p * p * (3 - 2 * p);
            foreach (GemMotion motion in motions)
            {
                Rect from = GemRect(motion.FromX, motion.FromY), to = GemRect(motion.ToX, motion.ToY);
                Rect rect = new Rect(Mathf.Lerp(from.x, to.x, eased), Mathf.Lerp(from.y, to.y, eased), 62, 62);
                float alpha = 1;
                if (motion.Disappears)
                {
                    if (BoardRules.IsSpecial(motion.Kind))
                    {
                        Color beam = GemColor(motion.Kind); beam.a = (1 - p) * .48f;
                        Rect line = BoardRules.IsRow(motion.Kind) ? new Rect(16, from.center.y - 9, 568, 18) : new Rect(from.center.x - 9, 16, 18, 568);
                        Rounded(line, beam, 8);
                    }
                    float size = p < .2f ? 1 + p : 1.2f * (1 - (p - .2f) / .8f);
                    rect = new Rect(rect.center.x - 31 * size, rect.center.y - 31 * size, 62 * size, 62 * size);
                    alpha = 1 - p;
                    Color spark = GemColor(motion.Kind); spark.a = (1 - p) * .9f;
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * Mathf.PI * .4f + motion.FromX;
                        Vector2 center = from.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (12 + p * 38);
                        Image(new Rect(center.x - 3, center.y - 3, 6, 6), circle, spark);
                    }
                }
                else if (falling && motion.FromY != motion.ToY)
                {
                    float squash = Mathf.Sin(Mathf.Clamp01((p - .78f) / .22f) * Mathf.PI) * .10f;
                    rect.x -= 31 * squash; rect.width += 62 * squash; rect.y += 62 * squash; rect.height -= 62 * squash;
                }
                Gem(rect, motion.Kind, alpha);
            }
        }

        private static Color GemColor(TileKind kind)
        {
            int rgb = GemArt.Colors[(int)BoardRules.ColorOf(kind)];
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private void Sidebar()
        {
            Rounded(new Rect(700, 238, 340, 600), Panel, 24);
            GUI.Label(new Rect(726, 263, 285, 25), "BÖLÜM 0" + (levelIndex + 1) + "  /  HEDEFİN", eyebrow);
            Rounded(new Rect(724, 312, 292, 226), new Color32(29, 53, 57, 255), 18);
            Gem(new Rect(743, 331, 64, 64), game.Level.Target);
            GUI.Label(new Rect(821, 338, 178, 30), Campaign.TargetNames[levelIndex] + " topla", body);
            GUI.Label(new Rect(822, 368, 175, 30), Campaign.ShapeNames[levelIndex], small);
            GUI.Label(new Rect(743, 408, 247, 72), Math.Min(shownCollected, game.Level.TargetCount) + " / " + game.Level.TargetCount, number);
            Rounded(new Rect(746, 493, 246, 10), Background, 5);
            if (progressFill > 0) Rounded(new Rect(746, 493, 246 * progressFill, 10), GemColor(game.Level.Target), 5);
            GUI.Label(new Rect(728, 569, 264, 25), "KALAN HAMLE", eyebrow);
            SetTextColor(number, shownMoves <= 5 ? new Color32(255, 185, 123, 255) : Color.white);
            GUI.Label(new Rect(725, 596, 130, 75), shownMoves.ToString("00"), number);
            SetTextColor(number, Color.white);
            GUI.Label(new Rect(858, 589, 145, 24), "PUAN", eyebrow);
            GUI.Label(new Rect(855, 615, 155, 44), shownScore.ToString("N0"), centered);
            GUI.Label(new Rect(728, 677, 280, 25), "REKOR   " + bestScore.ToString("N0"), small);
            GUI.Label(new Rect(728, 708, 280, 25), combo > 1 ? "ZİNCİR  ×" + combo + "   /   ÇARPAN ×" + Math.Min(combo, 5) : "Dörtlü eşleştir → çizgi kristali", eyebrow);
            if (Button(new Rect(724, 754, 132, 52), "İpucu", false, !busy && game.Status == GameStatus.Playing)) ShowHint(true);
            if (Button(new Rect(868, 754, 148, 52), "Yeniden", true)) Restart();
        }

        private void EndCard()
        {
            bool won = game.Status == GameStatus.Won;
            Rounded(BoardRect, new Color(Background.r, Background.g, Background.b, .90f), 24);
            Rounded(new Rect(115, 377, 490, 306), new Color32(36, 58, 76, 255), 24);
            if (won)
            {
                for (int i = 0; i < (reducedMotion ? 0 : 28); i++)
                {
                    float t = (Time.unscaledTime - endTime) * 54 + i * 29;
                    float x = 88 + (i * 137 % 540), y = 260 + t % 540;
                    Rounded(new Rect(x + Mathf.Sin(t * .03f + i) * 12, y, 5, 9), GemColor((TileKind)(i % 5)), 2);
                }
            }
            Gem(new Rect(326, 400, 68, 68), game.Level.Target);
            GUI.Label(new Rect(137, 480, 446, 58), won ? (levelIndex == Campaign.Count - 1 ? "Üç bahçe, tek ustalık." : "Bahçe ışıldıyor!") : "Bir kez daha?", centered);
            GUIStyle caption = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(146, 539, 428, 46), won ? game.Score.ToString("N0") + " puan   ·   " + game.Stars + "/3 yıldız\nKalan her hamle: +100 puan" : shownCollected + "/" + game.Level.TargetCount + " kristal   ·   " + game.Score.ToString("N0") + " puan", caption);
            string action = won && levelIndex < Campaign.Count - 1 ? "Sonraki bahçeye geç" : "Bu bahçeyi yeniden oyna";
            if (Button(new Rect(173, 609, 374, 50), action, true))
            {
                if (won && levelIndex < Campaign.Count - 1) levelIndex++;
                Restart();
            }
        }

        private void KeyboardInput()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape) { settingsOpen = !settingsOpen; dragOrigin = null; e.Use(); return; }
            if (settingsOpen || busy || game.Status != GameStatus.Playing) return;
            int dx = 0, dy = 0;
            switch (e.keyCode)
            {
                case KeyCode.LeftArrow: dx = -1; break;
                case KeyCode.RightArrow: dx = 1; break;
                case KeyCode.UpArrow: dy = 1; break;
                case KeyCode.DownArrow: dy = -1; break;
                case KeyCode.Space: case KeyCode.Return: keyboardVisible = true; Select(keyboardCell); e.Use(); return;
                case KeyCode.H: ShowHint(true); e.Use(); return;
                default: return;
            }
            keyboardCell = new Cell(Mathf.Clamp(keyboardCell.X + dx, 0, 7), Mathf.Clamp(keyboardCell.Y + dy, 0, 7));
            keyboardVisible = true; lastInteraction = Time.unscaledTime; e.Use();
        }

        private void Settings()
        {
            Fill(new Rect(0, 0, CanvasWidth, CanvasHeight), new Color(0, .03f, .04f, .86f));
            Rounded(new Rect(260, 180, 580, 580), Panel, 24);
            GUI.Label(new Rect(300, 215, 490, 52), "Kısa bir mola", title);
            GUI.Label(new Rect(303, 283, 485, 55), "Üçlü eşleştir, hedef kristalleri topla.\nDörtlü eşleşme çizgi kristali üretir.", small);
            GUI.Label(new Rect(303, 353, 490, 69), "Çizgili kristali komşusuyla değiştir: bir satır veya sütun temizlenir. Zincirler tek hamlede daha çok puan getirir.", body);
            if (Button(new Rect(302, 449, 496, 52), audioFeedback.Muted ? "Ses: Kapalı" : "Ses: Açık", false))
            {
                audioFeedback.Muted = !audioFeedback.Muted;
                PlayerPrefs.SetInt("Garden.Muted", audioFeedback.Muted ? 1 : 0); PlayerPrefs.Save();
                audioFeedback.Play(0);
            }
            if (Button(new Rect(302, 515, 496, 52), reducedMotion ? "Hareket: Azaltılmış" : "Hareket: Tam", false))
            {
                reducedMotion = !reducedMotion;
                PlayerPrefs.SetInt("Garden.ReducedMotion", reducedMotion ? 1 : 0); PlayerPrefs.Save();
            }
            GUI.Label(new Rect(303, 590, 490, 64), "Tıkla veya sürükle. Klavye: oklar + Enter.\nH: ipucu  ·  Esc: mola\nYıldızlar: kazan, 3+ hamle bırak, yüksek puan topla.", small);
            if (Button(new Rect(302, 675, 496, 52), "Bahçeye dön", true))
            { settingsOpen = false; lastInteraction = Time.unscaledTime; }
        }

        private void OnGUI()
        {
            if (game == null || gems == null) return;
            Styles();
            KeyboardInput();
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / CanvasWidth, Screen.height / CanvasHeight));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - CanvasWidth * scale) / 2, (Screen.height - CanvasHeight * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Image(new Rect(0, 0, CanvasWidth, CanvasHeight), backdrop, Color.white);
            GUI.enabled = previousEnabled && !settingsOpen;
            for (int i = 0; i < (reducedMotion ? 0 : 18); i++)
            {
                float opacity = .10f + .05f * Mathf.Sin(Time.unscaledTime * .8f + i);
                Image(new Rect((i * 173 + 43) % 1080, (i * 97 + 19) % 910, 3, 3), circle, new Color(Mint.r, Mint.g, Mint.b, opacity));
            }
            GUI.Label(new Rect(64, 28, 760, 25), "PRIZMA ATELIER   /   BİR KRİSTAL BULMACASI", eyebrow);
            GUI.Label(new Rect(60, 65, 780, 77), "Prizma Bahçesi", title);
            if (Button(new Rect(900, 62, 140, 48), "Mola / Ayar", false)) { settingsOpen = true; dragOrigin = null; }
            for (int i = 0; i < Campaign.Count; i++)
            {
                bool available = i <= unlocked;
                string stars = PlayerPrefs.GetInt("Garden.Stars." + i, 0) > 0 ? "  ·  " + PlayerPrefs.GetInt("Garden.Stars." + i, 0) + " yıldız" : "";
                string label = available ? "0" + (i + 1) + "  " + Campaign.Names[i] + stars : "0" + (i + 1) + "  Kilitli bahçe";
                if (Button(new Rect(60 + i * 328, 151, 316, 45), label, i == levelIndex, available && !busy)) { levelIndex = i; Restart(); }
            }
            GUI.Label(new Rect(66, 211, 500, 25), Campaign.Names[levelIndex].ToUpperInvariant(), eyebrow);
            GUI.Label(new Rect(445, 211, 220, 25), busy ? "ZİNCİR ÇÖZÜLÜYOR" : "4 EŞLEŞME → ÇİZGİ", eyebrow);
            DrawBoard();
            Sidebar();
            GUI.Label(new Rect(68, 866, 965, 45), message, body);
            if (!busy && game.Status != GameStatus.Playing) EndCard();
            GUI.enabled = previousEnabled;
            if (settingsOpen) Settings();
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
            GUI.enabled = previousEnabled;
        }
    }
}
