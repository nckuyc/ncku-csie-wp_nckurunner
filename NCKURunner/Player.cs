using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

namespace NCKURunner
{
    public class Player
    {
        public float X { get; private set; }
        public float Y { get; private set; }
        public int Width { get; private set; } = 90;
        public int Height { get; private set; } = 120;
        
        public bool IsDead { get; set; } = false;

        private float velocityY = 0;
        private float gravity = 1.5f;
        private float jumpStrength = -22f;
        private float groundY;
        private bool isJumping = false;
        private bool isDucking = false;
        private bool canDoubleJump = false; // 新增：是否可二段跳

        // 道具效果相關
        public bool IsInvincible { get; private set; } = false;
        public Dictionary<ItemType, float> ActiveEffects { get; private set; } = new Dictionary<ItemType, float>();
        private float originalJumpStrength = -22f;
        private int originalWidth = 90;
        private int originalHeight = 120;

        // 動畫相關
        private int animFrame = 0;
        private float animTimer = 0;
        private Image[] runImages; // 改用圖片陣列
        private Image duckImage;   // 蹲下圖片
        private Image jumpImage;   // 跳躍圖片
        
        // 死亡動畫變數
        public bool IsDeathAnimFinished { get; private set; } = false;
        private float deathAngle = 0f;
        private float deathScale = 1.0f;

        // 備用顏色 (若圖片載入失敗)
        private Color deadColor = Color.Gray;

        public Player(float x, float groundY)
        {
            this.X = x;
            this.groundY = groundY;
            this.Y = groundY - Height;
            this.originalJumpStrength = this.jumpStrength; // 記錄初始跳躍力

            LoadImages();
        }

        private void LoadImages()
        {
            try
            {
                // 1. 優先檢查執行檔旁邊的 assets (發布後通常在這裡)
                string basePath = Path.Combine(Application.StartupPath, "assets");

                // 2. 如果找不到，檢查專案目錄 (開發時通常在這裡: bin\Debug\..\..\assets)
                if (!Directory.Exists(basePath))
                {
                    // 往上找兩層回到專案根目錄
                    string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                    if (Directory.Exists(devPath))
                    {
                        basePath = devPath;
                    }
                }

                if (Directory.Exists(basePath))
                {
                    runImages = new Image[]
                    {
                        Image.FromFile(Path.Combine(basePath, "player1.png")),
                        Image.FromFile(Path.Combine(basePath, "player2.png")),
                        Image.FromFile(Path.Combine(basePath, "player3.png"))
                    };
                    
                    // 載入蹲下圖片
                    string squatPath = Path.Combine(basePath, "playerSquat1.png");
                    if (File.Exists(squatPath))
                        duckImage = Image.FromFile(squatPath);
                    else
                        duckImage = runImages[0]; // 若沒圖則用跑步圖代替

                    // 載入跳躍圖片
                    string jumpPath = Path.Combine(basePath, "playerJump.png");
                    if (File.Exists(jumpPath))
                        jumpImage = Image.FromFile(jumpPath);
                    else
                        jumpImage = runImages[1]; // 若沒圖則用跑步圖代替
                }
                else
                {
                    // 真的找不到，印出 debug 訊息 (可在 VS 的輸出視窗看到)
                    System.Diagnostics.Debug.WriteLine($"找不到 assets 資料夾，搜尋路徑: {basePath}");
                    runImages = null;
                }
            }
            catch (Exception ex)
            {
                // 若載入失敗，初始化為 null
                System.Diagnostics.Debug.WriteLine($"載入圖片發生錯誤: {ex.Message}");
                runImages = null;
            }
        }

        public void Update(float gameSpeed) // 接收遊戲速度
        {
            // 更新道具效果計時
            if (ActiveEffects.Count > 0)
            {
                List<ItemType> toRemove = new List<ItemType>();
                foreach (var key in new List<ItemType>(ActiveEffects.Keys))
                {
                    ActiveEffects[key] -= 1; // 每一幀減少
                    if (ActiveEffects[key] <= 0)
                    {
                        toRemove.Add(key);
                    }
                }

                if (toRemove.Count > 0)
                {
                    foreach (var key in toRemove) ActiveEffects.Remove(key);
                    RecalculateStats();
                }
            }

            // 物理重力
            if (isJumping)
            {
                velocityY += gravity;
                Y += velocityY;

                if (Y > groundY - Height)
                {
                    Y = groundY - Height;
                    isJumping = false;
                    velocityY = 0;
                    canDoubleJump = false; // 落地重置
                }
            }

            // 動畫計時器
            // 速度越快，animTimer 增加越快，動畫切換越快
            // 基礎速度 8f，假設每 5 ticks 換圖 -> 閾值約 40 (8 * 5)
            // 現在我們累積 speed，當累積超過閾值時切換
            if (!isJumping && !IsDead)
            {
                animTimer += gameSpeed;
                if (animTimer > 40) // 閾值可調整，越小切換越快
                {
                    if (runImages != null)
                        animFrame = (animFrame + 1) % runImages.Length;
                    animTimer = 0;
                }
            }
        }

        public void ApplyEffect(ItemType type)
        {
            if (type == ItemType.ClearObstacles) return; // 此效果為一次性，不需持續

            float duration = 600; // 預設 10 秒
            if (type == ItemType.Invincible) duration = 180; // 無敵 3 秒

            if (ActiveEffects.ContainsKey(type))
                ActiveEffects[type] = duration;
            else
                ActiveEffects.Add(type, duration);

            RecalculateStats();
        }

        public void ResetEffects()
        {
            ActiveEffects.Clear();
            RecalculateStats();
        }

        private void RecalculateStats()
        {
            // 重置為初始值
            Width = originalWidth;
            Height = originalHeight;
            jumpStrength = originalJumpStrength;
            IsInvincible = false;

            // 依序套用效果
            if (ActiveEffects.ContainsKey(ItemType.Giant))
            {
                Width = (int)(originalWidth * 1.5);
                Height = (int)(originalHeight * 1.5);
            }
            
            if (ActiveEffects.ContainsKey(ItemType.Mini))
            {
                // 疊加：如果已經變大，再變小
                Width = (int)(Width * 0.5); 
                Height = (int)(Height * 0.5);
            }

            if (ActiveEffects.ContainsKey(ItemType.JumpBoost))
            {
                jumpStrength = -30f;
            }

            if (ActiveEffects.ContainsKey(ItemType.Invincible))
            {
                IsInvincible = true;
            }

            // 調整 Y 避免卡在地板下
            if (!isJumping) Y = groundY - Height;
        }

        public void UpdateDeathAnimation()
        {
            if (!IsDead) return;

            deathAngle += 20f;       // 旋轉速度
            deathScale -= 0.04f;     // 縮小速度
            Y += 8f;                 // 下墜速度

            if (deathScale <= 0f)
            {
                deathScale = 0f;
                IsDeathAnimFinished = true;
            }
        }

        public void Jump()
        {
            if (!isJumping && !isDucking)
            {
                // 第一段跳躍
                isJumping = true;
                velocityY = jumpStrength;
                canDoubleJump = true; // 允許二段跳
            }
            else if (isJumping && canDoubleJump && !isDucking)
            {
                // 二段跳躍
                velocityY = jumpStrength; // 力道相同或可調整
                canDoubleJump = false; // 消耗二段跳機會
            }
        }

        public void Duck(bool active)
        {
            if (isJumping) return;

            isDucking = active;
            if (isDucking)
            {
                Height = 60; 
                Width = 70;
                Y = groundY - Height;
            }
            else
            {
                Height = 120; 
                Width = 90;
                Y = groundY - Height;
            }
        }

        public Rectangle GetBounds()
        {
            return new Rectangle((int)X, (int)Y, Width, Height);
        }

        public void Draw(Graphics g)
        {
            if (IsDead)
            {
                // 若縮放值過小 (接近 0) 則不繪製，避免 ScaleTransform 拋出例外
                if (deathScale <= 0.001f) return;

                // 死亡動畫：旋轉 + 縮小
                var state = g.Save();
                
                float cx = X + Width / 2f;
                float cy = Y + Height / 2f;

                g.TranslateTransform(cx, cy);
                g.RotateTransform(deathAngle);
                g.ScaleTransform(deathScale, deathScale);
                g.TranslateTransform(-cx, -cy);

                // 繪製當前圖片 (使用第一張跑步圖或跳躍圖)
                Image img = (runImages != null && runImages.Length > 0) ? runImages[0] : null;
                if (img != null)
                    g.DrawImage(img, X, Y, Width, Height);
                else
                    using (Brush b = new SolidBrush(Color.Gray)) g.FillRectangle(b, X, Y, Width, Height);

                g.Restore(state);
                return;
            }

            if (runImages != null && runImages.Length > 0)
            {
                Image imgToDraw = runImages[animFrame];

                if (IsDead)
                {
                    // 死亡時畫灰色濾鏡或特定圖，這裡簡單畫原圖並加灰色遮罩
                    g.DrawImage(imgToDraw, X, Y, Width, Height);
                    using (Brush b = new SolidBrush(Color.FromArgb(128, Color.Gray)))
                    {
                        g.FillRectangle(b, X, Y, Width, Height);
                    }
                }
                else if (isJumping)
                {
                    // 跳躍時顯示跳躍圖
                    g.DrawImage(jumpImage ?? runImages[1], X, Y, Width, Height);
                }
                else if (isDucking)
                {
                    // 蹲下時
                    g.DrawImage(duckImage, X, Y, Width, Height);
                }
                else
                {
                    // 跑步動畫
                    g.DrawImage(imgToDraw, X, Y, Width, Height);
                }

                // 繪製無敵特效 (閃爍光圈)
                if (IsInvincible)
                {
                    // 取得無敵剩餘時間
                    float timeLeft = ActiveEffects.ContainsKey(ItemType.Invincible) ? ActiveEffects[ItemType.Invincible] : 0;
                    
                    if ((int)(timeLeft / 5) % 2 == 0) // 閃爍
                    {
                        using (Pen p = new Pen(Color.Gold, 3))
                        {
                            g.DrawEllipse(p, X - 5, Y - 5, Width + 10, Height + 10);
                        }
                    }
                }
            }
            else
            {
                // 備用繪圖 (若圖片載入失敗)
                Color c = IsDead ? deadColor : Color.Blue;
                using (Brush b = new SolidBrush(c))
                {
                    g.FillRectangle(b, X, Y, Width, Height);
                }
            }
        }
    }
}