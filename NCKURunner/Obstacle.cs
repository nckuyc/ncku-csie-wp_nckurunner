using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NCKURunner
{
    // 定義障礙物設定
    public class ObstacleInfo 
    {
        public int HeightType; // 0:地面, 1:鳥(低空), 2:高空
        public string[] ImageNames; // 改用圖片檔名陣列
        public float Scale = 1.0f; // 縮放比例 (預設 1.5)
        public bool Flipped = false; // 是否左右翻轉 (預設 false)
    }

    public class Obstacle
    {
        public float X { get; private set; }
        public float Y { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        
        // 移除 IsBird，改用 HeightType 判斷
        private int heightType; 
        private bool flipped; // 新增 flipped 狀態

        // 動畫相關
        private int animFrame = 0;
        private float animTimer = 0;
        private Image[] images;
        
        // 靜態資源快取 (改為快取單張圖片)
        private static Dictionary<string, Image> _imageCache = new Dictionary<string, Image>();
        private static Random _rnd = new Random();

        // 紫粉色塊輪播 (備用)
        private Color[] fallbackColors = { Color.Purple, Color.HotPink, Color.MediumOrchid, Color.Magenta };

        // --- 在這裡定義多種障礙物 ---
        private static readonly List<ObstacleInfo> ObstacleTypes = new List<ObstacleInfo>
        {
            // Height: 0 (平面)
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "BlueBus1.png", "BlueBus2.png" },Flipped = true,  Scale = 0.7f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "RedBus1.png", "RedBus2.png" },Flipped = true, Scale = 0.7f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "YellowBus1.png", "YellowBus2.png" },Flipped = true, Scale = 0.7f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "Block1.png" },Flipped = true, Scale = 0.2f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "Block2.png" }, Scale = 0.15f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "Cat.png" }, Scale = 0.2f },
            new ObstacleInfo { HeightType = 0, ImageNames = new[] { "Bicycle.png" },Flipped = true, Scale = 0.2f },

            // Height: 1 (鳥/低空)
            new ObstacleInfo { HeightType = 1, ImageNames = new[] { "twitter1.png", "twitter2.png", "twitter3.png", "twitter4.png" }, Flipped = true, Scale = 0.3f }, // 範例：鳥左右翻轉
            new ObstacleInfo { HeightType = 1, ImageNames = new[] { "jet1.png", "jet2.png" }, Flipped = true, Scale = 0.6f }, // 範例：無人機
            new ObstacleInfo { HeightType = 1, ImageNames = new[] { "Balls.png" }, Flipped = true, Scale = 0.6f }, // 範例：無人機
            new ObstacleInfo { HeightType = 1, ImageNames = new[] { "PaperPlane.png" }, Flipped = true, Scale = 0.3f }, // 範例：無人機

            // Height: 2 (更高的高空)
            new ObstacleInfo { HeightType = 2, ImageNames = new[] { "Balloon1.png", "Balloon2.png", "Balloon3.png", "Balloon4.png" }, Scale = 0.4f }, // 範例：熱氣球
            new ObstacleInfo { HeightType = 2, ImageNames = new[] { "meteor1.png", "meteor2.png", "meteor3.png", "meteor4.png" },Flipped = true, Scale = 0.4f }, // 範例：熱氣球
            new ObstacleInfo { HeightType = 2, ImageNames = new[] { "Moon1.png" }, Scale = 0.2f } // 範例：熱氣球
        };

        public Obstacle(float startX, float groundY, bool isBird)
        {
            this.X = startX;

            // 1. 根據 isBird 篩選候選名單 (相容舊邏輯)
            // isBird=true -> 選 HeightType > 0
            // isBird=false -> 選 HeightType == 0
            var candidates = ObstacleTypes.Where(t => isBird ? t.HeightType > 0 : t.HeightType == 0).ToList();

            // 若無定義則使用預設
            ObstacleInfo selected = candidates.Count > 0 
                ? candidates[_rnd.Next(candidates.Count)] 
                : new ObstacleInfo { HeightType = isBird ? 1 : 0, ImageNames = new string[0] };

            this.heightType = selected.HeightType;
            this.flipped = selected.Flipped; // 設定翻轉

            // 2. 載入圖片
            LoadImages(selected.ImageNames);

            // 3. 設定尺寸 (根據圖片大小 * Scale)
            if (images != null && images.Length > 0 && images[0] != null)
            {
                Width = (int)(images[0].Width * selected.Scale);
                Height = (int)(images[0].Height * selected.Scale);
            }
            else
            {
                // 預設尺寸
                Width = isBird ? 60 : 45;
                Height = isBird ? 45 : 75;
            }

            // 4. 設定 Y 座標
            switch (heightType)
            {
                case 2: // 更高的高空
                    Y = groundY - Height - 180; 
                    break;
                case 1: // 鳥 (低空)
                    Y = groundY - Height - 100; 
                    break;
                case 0: // 地面
                default:
                    Y = groundY - Height;
                    break;
            }
        }

        private void LoadImages(string[] imageNames)
        {
            if (imageNames == null || imageNames.Length == 0)
            {
                images = null;
                return;
            }

            List<Image> loadedImages = new List<Image>();

            // 尋找路徑 (優先找 assets)
            string basePath = Path.Combine(Application.StartupPath, "assets");
            
            // 開發環境路徑 fallback
            if (!Directory.Exists(basePath))
            {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }

            // Debug: 印出搜尋路徑
            System.Diagnostics.Debug.WriteLine($"[Obstacle] 搜尋圖片路徑: {basePath}");

            foreach (var name in imageNames)
            {
                if (_imageCache.ContainsKey(name))
                {
                    loadedImages.Add(_imageCache[name]);
                    continue;
                }

                try
                {
                    string fullPath = Path.Combine(basePath, name);
                    if (File.Exists(fullPath))
                    {
                        Image img = Image.FromFile(fullPath);
                        _imageCache[name] = img;
                        loadedImages.Add(img);
                        System.Diagnostics.Debug.WriteLine($"[Obstacle] 成功載入: {name}");
                    }
                    else
                    {
                        // Debug: 印出找不到的檔案
                        System.Diagnostics.Debug.WriteLine($"[Obstacle] 找不到檔案: {fullPath}");
                        
                        // 嘗試列出該目錄下所有檔案，幫助除錯
                        if (Directory.Exists(basePath))
                        {
                            var files = Directory.GetFiles(basePath);
                            System.Diagnostics.Debug.WriteLine($"[Obstacle] 目錄下現有檔案: {string.Join(", ", files.Select(Path.GetFileName))}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Debug: 印出例外錯誤
                    System.Diagnostics.Debug.WriteLine($"[Obstacle] 載入例外 {name}: {ex.Message}");
                }
            }

            if (loadedImages.Count > 0)
                images = loadedImages.ToArray();
            else
                images = null;
        }

        public void Move(float speed)
        {
            X -= speed;

            // 更新動畫
            // 如果有圖片，依圖片張數輪播；如果沒圖片，依 fallbackColors 張數輪播
            int maxFrames = (images != null && images.Length > 0) ? images.Length : fallbackColors.Length;
            
            if (maxFrames > 1)
            {
                animTimer += speed; // 速度越快動畫越快
                if (animTimer > 20) // 閾值
                {
                    animFrame = (animFrame + 1) % maxFrames;
                    animTimer = 0;
                }
            }
        }

        public Rectangle GetBounds()
        {
            // 縮小碰撞箱，讓判斷較寬鬆 (左右上下各縮減約 10%)
            int marginX = (int)(Width * 0.1f);
            int marginY = (int)(Height * 0.1f);
            
            // 確保至少縮減 5px (維持原本的最小縮減量)
            if (marginX < 5) marginX = 5;
            if (marginY < 5) marginY = 5;

            return new Rectangle((int)X + marginX, (int)Y + marginY, Width - 2 * marginX, Height - 2 * marginY);
        }

        public void Draw(Graphics g)
        {
            if (images != null && images.Length > 0)
            {
                // 防止 animFrame 超出範圍
                int frame = animFrame % images.Length;
                Image img = images[frame];

                if (flipped)
                {
                    // 繪製翻轉圖片
                    var state = g.Save();
                    // 移動原點到圖片中心
                    g.TranslateTransform(X + Width / 2.0f, Y + Height / 2.0f);
                    // 水平翻轉
                    g.ScaleTransform(-1, 1);
                    // 繪製圖片 (中心點對齊原點)
                    g.DrawImage(img, -Width / 2.0f, -Height / 2.0f, Width, Height);
                    g.Restore(state);
                }
                else
                {
                    g.DrawImage(img, X, Y, Width, Height);
                }
            }
            else
            {
                // 備用繪圖：紫粉色塊輪播
                int frame = animFrame % fallbackColors.Length;
                using (Brush b = new SolidBrush(fallbackColors[frame]))
                {
                    g.FillRectangle(b, X, Y, Width, Height);
                }
                
                // 簡單標示
                if (heightType > 0)
                    g.FillRectangle(Brushes.White, X + 10, Y + 10, 10, 5); // 翅膀
            }
        }
    }
}