using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace NCKURunner
{
    public enum ItemType
    {
        Giant,          // 變大
        Mini,           // 變小
        Invincible,     // 無敵
        ClearObstacles, // 清除障礙物
        JumpBoost       // 跳躍增益
    }

    public class ItemInfo
    {
        public ItemType Type;
        public string[] ImageNames;
        public string IconImageName; // 新增：UI 圖示名稱
        public float Scale = 1.0f;
    }

    public class Item
    {
        public float X { get; private set; }
        public float Y { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public ItemType Type { get; private set; }
        public bool Collected { get; set; } = false;

        private Image[] images;
        private int animFrame = 0;
        private float animTimer = 0;

        private static Dictionary<string, Image> _imageCache = new Dictionary<string, Image>();
        
        // 定義道具資訊
        public static readonly List<ItemInfo> ItemTypes = new List<ItemInfo>
        {
            new ItemInfo { Type = ItemType.Giant, ImageNames = new[] { "Boost1.png" }, IconImageName = "Boost1.png", Scale = 0.1f },
            new ItemInfo { Type = ItemType.Mini, ImageNames = new[] { "Boost6.png" }, IconImageName = "Boost6.png", Scale = 0.1f },
            new ItemInfo { Type = ItemType.Invincible, ImageNames = new[] { "Boost4.png" }, IconImageName = "Boost4.png", Scale = 0.2f },
            new ItemInfo { Type = ItemType.ClearObstacles, ImageNames = new[] { "Boost3.png" }, IconImageName = "Boost3.png", Scale = 0.1f },
            new ItemInfo { Type = ItemType.JumpBoost, ImageNames = new[] { "Boost5.png" }, IconImageName = "Boost5.png", Scale = 0.1f }
        };

        public Item(float startX, float groundY, ItemType type)
        {
            this.X = startX;
            this.Type = type;

            // 取得道具設定
            var info = ItemTypes.FirstOrDefault(t => t.Type == type);
            if (info == null) info = new ItemInfo { Type = type, ImageNames = new string[0] };

            // 載入圖片
            LoadImages(info.ImageNames);

            // 設定尺寸
            if (images != null && images.Length > 0)
            {
                Width = (int)(images[0].Width * info.Scale);
                Height = (int)(images[0].Height * info.Scale);
            }
            else
            {
                Width = 40;
                Height = 40;
            }

            // 設定位置 (隨機高度)
            Random rnd = new Random();
            if (rnd.Next(2) == 0)
                this.Y = groundY - Height - 20; // 地面附近
            else
                this.Y = groundY - Height - 120; // 空中
        }

        private void LoadImages(string[] imageNames)
        {
            if (imageNames == null || imageNames.Length == 0)
            {
                images = null;
                return;
            }

            List<Image> loadedImages = new List<Image>();
            string basePath = Path.Combine(Application.StartupPath, "assets");
            if (!Directory.Exists(basePath))
            {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }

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
                    }
                }
                catch { }
            }

            if (loadedImages.Count > 0)
                images = loadedImages.ToArray();
            else
                images = null;
        }

        public void Move(float speed)
        {
            X -= speed;

            // 動畫更新
            if (images != null && images.Length > 1)
            {
                animTimer += speed;
                if (animTimer > 20)
                {
                    animFrame = (animFrame + 1) % images.Length;
                    animTimer = 0;
                }
            }
        }

        public Rectangle GetBounds()
        {
            return new Rectangle((int)X, (int)Y, Width, Height);
        }

        public void Draw(Graphics g)
        {
            if (Collected) return;

            if (images != null && images.Length > 0)
            {
                g.DrawImage(images[animFrame % images.Length], X, Y, Width, Height);
            }
            else
            {
                // 備用繪圖：色球
                Color c = Color.White;
                string text = "?";
                switch (Type)
                {
                    case ItemType.Giant: c = Color.Orange; text = "大"; break;
                    case ItemType.Mini: c = Color.LightBlue; text = "小"; break;
                    case ItemType.Invincible: c = Color.Gold; text = "星"; break;
                    case ItemType.ClearObstacles: c = Color.Red; text = "炸"; break;
                    case ItemType.JumpBoost: c = Color.LimeGreen; text = "跳"; break;
                }
                
                using (Brush b = new SolidBrush(c))
                {
                    g.FillEllipse(b, X, Y, Width, Height);
                }
                g.DrawEllipse(Pens.Black, X, Y, Width, Height);
                
                // 繪製文字標示
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, new Font("Arial", 12, FontStyle.Bold), Brushes.Black, new RectangleF(X, Y, Width, Height), sf);
            }
        }
    }
}
