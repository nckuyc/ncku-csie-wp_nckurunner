using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;

namespace NCKURunner
{
    public partial class Form1 : Form
    {
        // 遊戲核心元件
        private Timer gameTimer;
        private Player player;
        private List<Obstacle> obstacles = new List<Obstacle>();
        private List<Item> items = new List<Item>(); // 新增：道具列表
        private Dictionary<ItemType, Image> itemImages = new Dictionary<ItemType, Image>(); // 新增：道具圖片快取
        private Random rnd = new Random();
        private SoundManager soundManager; // 音效管理器

        // 場景管理
        private List<Scene> scenes;
        private int currentSceneIndex = 0;
        private int sceneScoreCounter = 0; // 計算當前場景經過的分數
        private float bgScrollX = 0; // 背景捲動位置
        private float groundScrollX = 0; // 新增：地板捲動位置
        private float sceneNameX = 0; // 場景名稱跑馬燈位置
        private bool showSceneName = false; // 是否顯示場景名稱

        // UI 元件
        private Panel startPanel;
        private Label titleLabel;
        private Button btnStart;
        private Button btnExit;
        private Label lblHighScore;

        private Label lblGameOverScore;
        private Label lblGameOverHighScore; // 新增：結束畫面最高分
        private PictureBox pbGameOverCharacter; // 新增：結束畫面角色圖
        private Button btnRestart;
        private Button btnReturnToLobby; // 新增：回到大廳按鈕

        // 參數
        private float gameSpeed = 8f;
        private float groundY;
        private int score = 0;
        private bool isGameOver = false;

        // 高分儲存
        private int highScore = 0;
        private string highScoreFile;

        public Form1() {
            // 基本視窗設定
            this.DoubleBuffered = true; // 重要：防止畫面閃爍
            // 還原視窗大小
            this.Width = 900;
            this.Height = 500;
            this.Text = "NCKU Runner - Group 41";
            this.groundY = this.Height - 100; // 還原地板位置

            // Ensure the form receives key events before child controls so menus don't steal input
            this.KeyPreview = true;

            // 啟動遊戲
            highScoreFile = Path.Combine(Application.UserAppDataPath, "highscore.txt");
            
            // 初始化 SoundManager (傳入 assets 路徑)
            string basePath = Path.Combine(Application.StartupPath, "assets");
            if (!Directory.Exists(basePath))
            {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }
            soundManager = new SoundManager(basePath);

            // 初始化場景
            InitScenes();
            LoadItemImages(); // 載入道具圖片

            // 建立 UI 並顯示開始選單
            SetupUI();
            LoadHighScore();
            ShowStartMenu();
        }

        private void InitScenes()
        {
            // 定義 14 個校區場景 (加入 GroundImages 與 BGM Key)
            scenes = new List<Scene>
            {
                new Scene { Name = "1. 雲平大樓(白天)", Range = 500, BackgroundImages = new[] { "BackGround1_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Day },
                new Scene { Name = "2. 雲平大樓(晚上)", Range = 500, BackgroundImages = new[] { "BackGround1_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "3. 體育室(白天)", Range = 500, BackgroundImages = new[] { "BackGround2_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Special },
                new Scene { Name = "4. 體育室(晚上)", Range = 500, BackgroundImages = new[] { "BackGround2_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "5. 榕園(白天)", Range = 500, BackgroundImages = new[] { "BackGround3_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Day },
                new Scene { Name = "6. 榕園(晚上)", Range = 500, BackgroundImages = new[] { "BackGround3_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "7. 台文系館(白天)", Range = 500, BackgroundImages = new[] { "BackGround4_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Special },
                new Scene { Name = "8. 台文系館(晚上)", Range = 500, BackgroundImages = new[] { "BackGround4_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "9. 成大醫院(白天)", Range = 500, BackgroundImages = new[] { "BackGround5_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Day },
                new Scene { Name = "10. 成大醫院(晚上)", Range = 500, BackgroundImages = new[] { "BackGround5_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "11. 總圖書館(白天)", Range = 500, BackgroundImages = new[] { "BackGround6_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Special },
                new Scene { Name = "12. 總圖書館(晚上)", Range = 500, BackgroundImages = new[] { "BackGround6_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night },
                new Scene { Name = "13. 航太草坪(白天)", Range = 500, BackgroundImages = new[] { "BackGround7_day.png" }, GroundImages = new[] { "Ground1.png" }, BGMKey = SoundManager.Keys.BGM_Day },
                new Scene { Name = "14. 航太草坪(晚上)", Range = 500, BackgroundImages = new[] { "BackGround7_night.png" }, GroundImages = new[] { "Ground2.png" }, BGMKey = SoundManager.Keys.BGM_Night }
            };

            // 載入圖片
            string basePath = Path.Combine(Application.StartupPath, "assets");
            if (!Directory.Exists(basePath))
            {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }

            foreach (var scene in scenes)
            {
                // Load BackgroundImages
                if (scene.BackgroundImages != null && scene.BackgroundImages.Length > 0)
                {
                    List<Image> imgs = new List<Image>();
                    foreach (var name in scene.BackgroundImages)
                    {
                        string path = Path.Combine(basePath, name);
                        if (File.Exists(path)) try { imgs.Add(Image.FromFile(path)); } catch { }
                    }
                    if (imgs.Count > 0) scene.LoadedImages = imgs.ToArray();
                }

                // Load GroundImages
                if (scene.GroundImages != null && scene.GroundImages.Length > 0)
                {
                    List<Image> imgs = new List<Image>();
                    foreach (var name in scene.GroundImages)
                    {
                        string path = Path.Combine(basePath, name);
                        if (File.Exists(path)) try { imgs.Add(Image.FromFile(path)); } catch { }
                    }
                    if (imgs.Count > 0) scene.LoadedGroundImages = imgs.ToArray();
                }
            }
        }

        private void PlaySceneBGM()
        {
            if (scenes == null || scenes.Count == 0) return;
            
            Scene current = scenes[currentSceneIndex];
            if (!string.IsNullOrEmpty(current.BGMKey))
            {
                soundManager.PlayBGMByKey(current.BGMKey);
            }
        }

        private void PlaySound(string key)
        {
            soundManager.Play(key);
        }

        private void LoadItemImages()
        {
            string basePath = Path.Combine(Application.StartupPath, "assets");
            if (!Directory.Exists(basePath))
            {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }

            foreach (var info in Item.ItemTypes)
            {
                // 使用 IconImageName 載入 UI 圖片
                if (!string.IsNullOrEmpty(info.IconImageName))
                {
                    string path = Path.Combine(basePath, info.IconImageName);
                    if (File.Exists(path))
                    {
                        try { itemImages[info.Type] = Image.FromFile(path); } catch { }
                    }
                }
                // Fallback: 如果沒有設定 IconImageName，嘗試使用 ImageNames[0]
                else if (info.ImageNames != null && info.ImageNames.Length > 0)
                {
                    string path = Path.Combine(basePath, info.ImageNames[0]);
                    if (File.Exists(path))
                    {
                        try { itemImages[info.Type] = Image.FromFile(path); } catch { }
                    }
                }
            }
        }

        private void SetupUI() {
            // 尋找 assets 路徑 (與 Player 邏輯相同)
            string basePath = Path.Combine(Application.StartupPath, "assets");
            if (!Directory.Exists(basePath)) {
                string devPath = Path.GetFullPath(Path.Combine(Application.StartupPath, @"..\..\assets"));
                if (Directory.Exists(devPath)) basePath = devPath;
            }

            // Start Panel
            startPanel = new Panel();
            startPanel.Size = new Size(this.Width, this.Height);
            startPanel.Location = new Point(0, 0);
            
            // 設定背景圖
            string bgPath = Path.Combine(basePath, "startMenu.png");
            if (File.Exists(bgPath)) {
                startPanel.BackgroundImage = Image.FromFile(bgPath);
                startPanel.BackgroundImageLayout = ImageLayout.Stretch;
            } else {
                startPanel.BackColor = Color.FromArgb(200, Color.LightGray);
            }
            
            startPanel.TabStop = false;

            titleLabel = new Label();
            titleLabel.Text = "成大跑跑 - 1132 視窗 G41";
            titleLabel.Font = new Font("Microsoft JhengHei", 36, FontStyle.Bold); // 還原字體
            titleLabel.ForeColor = Color.White; 
            titleLabel.BackColor = Color.Transparent; 
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(this.Width / 2 - 300, 140); // 還原位置
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;
            startPanel.Controls.Add(titleLabel);

            lblHighScore = new Label();
            lblHighScore.Text = "High Score: 0";
            lblHighScore.Font = new Font("Arial", 16, FontStyle.Bold); // 還原字體
            lblHighScore.ForeColor = Color.White;
            lblHighScore.BackColor = Color.Transparent;
            lblHighScore.AutoSize = true;
            lblHighScore.Location = new Point(this.Width / 2 - 80, 230); // 還原位置
            startPanel.Controls.Add(lblHighScore);

            // 按鈕排版調整
            btnStart = new Button();
            btnStart.Text = "開始遊戲";
            btnStart.Size = new Size(200, 60); // 還原大小
            btnStart.Location = new Point(this.Width / 2 - 200, 270); // 還原位置
            btnStart.FlatStyle = FlatStyle.Flat;
            btnStart.BackColor = Color.ForestGreen;
            btnStart.ForeColor = Color.White;
            btnStart.Font = new Font("Microsoft JhengHei", 14, FontStyle.Bold); // 還原字體
            btnStart.Click += (s, e) => {
                InitializeGame();
            };
            startPanel.Controls.Add(btnStart);

            btnExit = new Button();
            btnExit.Text = "離開";
            btnExit.Size = new Size(200, 60); // 還原大小
            btnExit.Location = new Point(this.Width / 2 + 20, 270); // 還原位置
            btnExit.FlatStyle = FlatStyle.Flat;
            btnExit.BackColor = Color.Firebrick;
            btnExit.ForeColor = Color.White;
            btnExit.Font = new Font("Microsoft JhengHei", 14, FontStyle.Bold); // 還原字體
            btnExit.Click += (s, e) => { Application.Exit(); };
            startPanel.Controls.Add(btnExit);

            this.Controls.Add(startPanel);

            // Game Over UI Controls (Directly on Form for transparency support)
            
            // 角色圖片
            pbGameOverCharacter = new PictureBox();
            pbGameOverCharacter.Size = new Size(150, 150);
            pbGameOverCharacter.SizeMode = PictureBoxSizeMode.Zoom;
            pbGameOverCharacter.Location = new Point(this.Width / 2 - 75, 50);
            pbGameOverCharacter.BackColor = Color.Transparent;
            pbGameOverCharacter.Visible = false;
            string deathCharPath = Path.Combine(basePath, "playerLost.png");
            if (File.Exists(deathCharPath)) {
                pbGameOverCharacter.Image = Image.FromFile(deathCharPath);
            }
            this.Controls.Add(pbGameOverCharacter);

            // 分數
            lblGameOverScore = new Label();
            lblGameOverScore.Text = "Score: 0";
            lblGameOverScore.Font = new Font("Arial", 24, FontStyle.Bold);
            lblGameOverScore.ForeColor = Color.White;
            lblGameOverScore.BackColor = Color.Transparent; 
            lblGameOverScore.AutoSize = true;
            lblGameOverScore.Visible = false;
            lblGameOverScore.Location = new Point(this.Width / 2 - 80, 220);
            lblGameOverScore.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lblGameOverScore);

            // 最高分
            lblGameOverHighScore = new Label();
            lblGameOverHighScore.Text = "High Score: 0";
            lblGameOverHighScore.Font = new Font("Arial", 18, FontStyle.Bold);
            lblGameOverHighScore.ForeColor = Color.Yellow;
            lblGameOverHighScore.BackColor = Color.Transparent;
            lblGameOverHighScore.AutoSize = true;
            lblGameOverHighScore.Visible = false;
            lblGameOverHighScore.Location = new Point(this.Width / 2 - 80, 270);
            lblGameOverHighScore.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lblGameOverHighScore);

            // 重新開始按鈕
            btnRestart = new Button();
            btnRestart.Text = "重新開始";
            btnRestart.Size = new Size(140, 50);
            btnRestart.Location = new Point(this.Width / 2 - 150, 330);
            btnRestart.FlatStyle = FlatStyle.Flat;
            btnRestart.BackColor = Color.ForestGreen; 
            btnRestart.ForeColor = Color.White;
            btnRestart.Font = new Font("Microsoft JhengHei", 14, FontStyle.Bold);
            btnRestart.Visible = false;
            btnRestart.Click += (s, e) => { InitializeGame(); };
            this.Controls.Add(btnRestart);

            // 回到大廳按鈕
            btnReturnToLobby = new Button();
            btnReturnToLobby.Text = "回到大廳";
            btnReturnToLobby.Size = new Size(140, 50);
            btnReturnToLobby.Location = new Point(this.Width / 2 + 10, 330);
            btnReturnToLobby.FlatStyle = FlatStyle.Flat;
            btnReturnToLobby.BackColor = Color.Orange; 
            btnReturnToLobby.ForeColor = Color.White;
            btnReturnToLobby.Font = new Font("Microsoft JhengHei", 14, FontStyle.Bold);
            btnReturnToLobby.Visible = false;
            btnReturnToLobby.Click += (s, e) => { ShowStartMenu(); };
            this.Controls.Add(btnReturnToLobby);
        }

        private void LoadHighScore() {
            try {
                if (File.Exists(highScoreFile)) {
                    var txt = File.ReadAllText(highScoreFile);
                    int v;
                    if (int.TryParse(txt, out v)) highScore = v;
                }
            } catch {
                highScore = 0;
            }
        }

        private void SaveHighScore() {
            try {
                var dir = Path.GetDirectoryName(highScoreFile);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(highScoreFile, highScore.ToString());
            } catch {
                // 忽略寫入錯誤
            }
        }

        private void ShowStartMenu() {
            // 停止遊戲計時器（若有）
            if (gameTimer != null) {
                gameTimer.Stop();
            }

            startPanel.Visible = true;
            
            // 隱藏 Game Over UI
            pbGameOverCharacter.Visible = false;
            lblGameOverScore.Visible = false;
            lblGameOverHighScore.Visible = false;
            btnRestart.Visible = false;
            btnReturnToLobby.Visible = false;

            isGameOver = false;
            player = null;
            lblHighScore.Text = $"High Score: {highScore}";

            // 播放大廳音樂
            if (soundManager != null)
            {
                soundManager.PlayBGMByKey(SoundManager.Keys.BGM_Lobby);
            }

            // Ensure form keeps focus so KeyPreview can process keys
            this.Focus();

            this.Invalidate();
        }

        private void InitializeGame() {
            gameSpeed = 10f; // 初始速度稍微加快
            score = 0;
            isGameOver = false;
            
            // 重置場景狀態
            currentSceneIndex = 0;
            sceneScoreCounter = 0;
            bgScrollX = 0;
            groundScrollX = 0;
            
            // 初始化場景名稱跑馬燈
            sceneNameX = this.Width;
            showSceneName = true;

            obstacles.Clear();
            items.Clear(); // 清除道具
            player = new Player(100, groundY); // 還原 X 位置

            // 隱藏 UI
            startPanel.Visible = false;
            
            // 隱藏 Game Over UI
            pbGameOverCharacter.Visible = false;
            lblGameOverScore.Visible = false;
            lblGameOverHighScore.Visible = false;
            btnRestart.Visible = false;
            btnReturnToLobby.Visible = false;

            // Ensure form has focus for input
            this.Focus();

            // 設定 Timer (約 60 FPS)
            if (gameTimer != null) gameTimer.Stop();
            gameTimer = new Timer();
            gameTimer.Interval = 16;
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            // 播放背景音樂
            PlaySceneBGM();
        }

        private void GameLoop(object sender, EventArgs e) {
            // 若已顯示 Game Over UI 則不執行
            if (isGameOver) return;

            // 處理死亡動畫
            if (player != null && player.IsDead) {
                player.UpdateDeathAnimation();
                this.Invalidate();

                if (player.IsDeathAnimFinished) {
                    ShowGameOverScreen();
                }
                return; // 暫停其他遊戲邏輯 (障礙物停止移動)
            }

            if (isGameOver) return;

            // 更新場景進度
            sceneScoreCounter++;
            bgScrollX += gameSpeed * 0.5f; // 背景捲動速度
            groundScrollX += gameSpeed; // 地板捲動速度 (跟隨遊戲速度)
            
            if (sceneScoreCounter >= scenes[currentSceneIndex].Range)
            {
                
                // 切換場景時加速
                gameSpeed += 0.5f;
                
                // 觸發跑馬燈
                sceneNameX = this.Width;
                showSceneName = true;
                sceneScoreCounter = 0;
                currentSceneIndex = (currentSceneIndex + 1) % scenes.Count;
                bgScrollX = 0; 
                groundScrollX = 0;
                
                // 切換場景音樂
                PlaySceneBGM();
            }

            // 1. 更新玩家 (傳入遊戲速度以控制動畫快慢)
            player?.Update(gameSpeed);

            // 2. 生成障礙物 (隨機)
            // 邏輯：如果場上沒障礙物，或最後一個障礙物離右邊夠遠，就有機率生成
            // 還原距離判定 (400)
            if (obstacles.Count == 0 || (this.Width - obstacles[obstacles.Count - 1].X > 400)) {
                if (rnd.Next(0, 100) < 5) // 5% 機率生成
                {
                    bool isBird = rnd.Next(0, 100) > 70; // 30% 機率是空中障礙
                    obstacles.Add(new Obstacle(this.Width + 50, groundY, isBird));
                }
            }

            // 生成道具 (機率較低，例如 0.2%)
            if (rnd.Next(0, 1000) < 2) 
            {
                // 隨機選擇一種道具
                ItemType type = (ItemType)rnd.Next(Enum.GetNames(typeof(ItemType)).Length);
                items.Add(new Item(this.Width + 50, groundY, type));
            }

            // 3. 更新障礙物與碰撞檢測
            for (int i = obstacles.Count - 1; i >= 0; i--) {
                obstacles[i].Move(gameSpeed);

                // 碰撞判定 (若無敵則忽略)
                if (player != null && !player.IsInvincible && player.GetBounds().IntersectsWith(obstacles[i].GetBounds())) {
                    // 觸發死亡狀態，開始播放動畫 (不立即停止 Timer)
                    player.IsDead = true;
                    PlaySound(SoundManager.Keys.Die); // 播放死亡音效
                    soundManager.StopBGM(); // 停止背景音樂
                }

                // 移除超出畫面的 (確保完全離開畫面再消失)
                if (obstacles[i].X + obstacles[i].Width < -50) { 
                    obstacles.RemoveAt(i);
                    score += 10; // 通過加分
                }
            }

            // 更新道具
            for (int i = items.Count - 1; i >= 0; i--)
            {
                items[i].Move(gameSpeed);
                
                // 碰撞檢測
                if (!items[i].Collected && player != null && player.GetBounds().IntersectsWith(items[i].GetBounds()))
                {
                    items[i].Collected = true;
                    PlaySound(SoundManager.Keys.Collect); // 播放音效

                    // 應用效果
                    if (items[i].Type == ItemType.ClearObstacles)
                    {
                        obstacles.Clear(); // 清除所有障礙物
                        score += 50; // 額外加分
                    }
                    else
                    {
                        player.ApplyEffect(items[i].Type);
                    }
                }

                // 移除
                if (items[i].X + items[i].Width < -50 || items[i].Collected)
                {
                    items.RemoveAt(i);
                }
            }

            // 4. 隨著分數增加速度 (難度曲線)
            score++;
            // if (score % 500 == 0) gameSpeed += 0.5f; // 改為切換場景時加速

            // 5. 畫面重繪
            this.Invalidate();
        }

        // 原本的 GameOver 方法改為顯示結算畫面
        private void ShowGameOverScreen() {
            // Stop timer and mark game over
            gameTimer?.Stop();
            
            if (isGameOver) return;

            isGameOver = true;
            
            // 更新並保存高分
            if (score > highScore) {
                highScore = score;
                SaveHighScore();
            }

            // 顯示 Game Over UI
            lblGameOverScore.Text = $"Score: {score}";
            lblGameOverHighScore.Text = $"High Score: {highScore}";
            
            // 重新置中 Label
            lblGameOverScore.Location = new Point((this.Width - lblGameOverScore.Width) / 2, 220);
            lblGameOverHighScore.Location = new Point((this.Width - lblGameOverHighScore.Width) / 2, 270);

            // 顯示控制項
            pbGameOverCharacter.Visible = true;
            lblGameOverScore.Visible = true;
            lblGameOverHighScore.Visible = true;
            btnRestart.Visible = true;
            btnReturnToLobby.Visible = true;
            
            // 確保控制項在最上層
            pbGameOverCharacter.BringToFront();
            lblGameOverScore.BringToFront();
            lblGameOverHighScore.BringToFront();
            btnRestart.BringToFront();
            btnReturnToLobby.BringToFront();

            startPanel.Visible = false;

            // 播放死亡 BGM
            soundManager.PlayBGMByKey(SoundManager.Keys.BGM_Death, false);

            // Ensure form receives key events after game over
            this.Focus();
            
            // 觸發重繪以顯示半透明背景
            this.Invalidate();
        }

        // --- 繪圖區 (Render) ---
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; // 開啟抗鋸齒

            // 1. 繪製背景
            DrawBackground(g);

            // 2. 繪製地板 (取代原本的黑線)
            DrawGround(g);

            // 3. 繪製玩家
            if (player != null) player.Draw(g);

            // 4. 繪製障礙物
            foreach (var obs in obstacles) {
                obs.Draw(g);
            }

            // 繪製道具
            foreach (var item in items) {
                item.Draw(g);
            }

            // 5. 繪製 UI
            // 分數顯示 (簡化)
            string scoreText = $"Score: {score}";
            Font scoreFont = new Font("Arial", 16, FontStyle.Bold);
            SizeF scoreSize = g.MeasureString(scoreText, scoreFont);
            
            // 繪製分數背景 (圓角矩形)
            using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                int radius = 10;
                Rectangle rect = new Rectangle(15, 15, (int)scoreSize.Width + 10, (int)scoreSize.Height + 10);
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                using (Brush b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) // 透明白色
                {
                    g.FillPath(b, path);
                }
            }
            g.DrawString(scoreText, scoreFont, Brushes.Black, 20, 20);

            // 顯示目前道具效果 (圖示版 - 調整位置與樣式)
            if (player != null && player.ActiveEffects.Count > 0)
            {
                int iconSize = 40;
                int padding = 10;
                int totalWidth = player.ActiveEffects.Count * (iconSize + padding) + padding;
                int bgHeight = iconSize + padding * 2;
                
                // 調整位置：左移一點 (距離右邊界 100px)
                int rightMargin = 100;
                int startX = this.Width - rightMargin - iconSize - padding;
                int startY = padding;
                
                // 繪製半透明圓角背景
                int bgX = this.Width - rightMargin - totalWidth;
                using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    int radius = 20;
                    Rectangle rect = new Rectangle(bgX, 0, totalWidth, bgHeight);
                    path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                    path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                    path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                    path.CloseFigure();
                    
                    using (Brush b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) // 透明白色
                    {
                        g.FillPath(b, path);
                    }
                }

                foreach (var kvp in player.ActiveEffects)
                {
                    ItemType type = kvp.Key;
                    float timer = kvp.Value;

                    // 閃爍邏輯：剩餘 3 秒 (180 frames) 內，每 10 frames 閃爍一次
                    if (timer < 180 && (timer % 20 < 10))
                    {
                        // Skip drawing (blink off)
                    }
                    else
                    {
                        if (itemImages.ContainsKey(type))
                        {
                            g.DrawImage(itemImages[type], startX, startY, iconSize, iconSize);
                        }
                        else
                        {
                            // Fallback text if image missing
                            string text = type.ToString().Substring(0, 1);
                            g.DrawString(text, new Font("Arial", 12), Brushes.Blue, startX, startY);
                        }
                    }
                    
                    // 往左排列
                    startX -= (iconSize + padding);
                }
            }

            if (isGameOver) {
                // 繪製半透明黑色背景
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                {
                    g.FillRectangle(brush, 0, 0, this.Width, this.Height);
                }
            }
        }

        private void DrawGround(Graphics g) {
            Scene currentScene = scenes[currentSceneIndex];
            int groundHeight = this.Height - (int)groundY; // 地板區域高度

            if (currentScene.LoadedGroundImages != null && currentScene.LoadedGroundImages.Length > 0)
            {
                int totalWidth = 0;
                foreach (var img in currentScene.LoadedGroundImages) totalWidth += img.Width;
                
                float currentX = -(groundScrollX % totalWidth);
                
                while (currentX < this.Width)
                {
                    foreach (var img in currentScene.LoadedGroundImages)
                    {
                        if (currentX + img.Width > 0)
                        {
                            g.DrawImage(img, currentX, groundY, img.Width, groundHeight);
                        }
                        currentX += img.Width;
                        if (currentX >= this.Width) break;
                    }
                }
            }
            else
            {
                // 備用：黑色地板
                g.FillRectangle(Brushes.Black, 0, groundY, this.Width, groundHeight);
                g.DrawString("地板 (Ground)", this.Font, Brushes.White, 10, groundY + 10);
            }
        }

        private void DrawBackground(Graphics g) {
            Scene currentScene = scenes[currentSceneIndex];
            
            // 繪製背景
            if (currentScene.LoadedImages != null && currentScene.LoadedImages.Length > 0)
            {
                // 計算總寬度
                int totalWidth = 0;
                foreach (var img in currentScene.LoadedImages) totalWidth += img.Width;
                
                // 確保總寬度足夠 (若圖片太少太小，可能需要重複邏輯，這裡簡化為輪播繪製)
                // 簡單實作：將圖片陣列視為一個長條，重複繪製直到填滿畫面
                
                float currentX = -(bgScrollX % totalWidth);
                
                // 為了填滿畫面，可能需要畫多次
                while (currentX < this.Width)
                {
                    foreach (var img in currentScene.LoadedImages)
                    {
                        if (currentX + img.Width > 0) // 優化：只畫看得到的
                        {
                            // 背景圖片位置以「地板」的上界為背景圖片的下界
                            // groundY 是地板的上界
                            // 所以圖片的 Y 座標應該是 groundY - img.Height
                            // 但為了填滿上方空間，我們假設圖片高度足夠，或者我們將其底部對齊 groundY
                            // 如果圖片不夠高，上方會留白；如果太高，上方會被裁切
                            // 這裡採用底部對齊邏輯
                            g.DrawImage(img, currentX, groundY - img.Height, img.Width, img.Height);
                        }
                        currentX += img.Width;
                        if (currentX >= this.Width) break;
                    }
                }
            }
            else
            {
                // 紫粉交替色塊
                int stripeWidth = 100;
                float offset = bgScrollX % (stripeWidth * 2);
                
                for (float x = -offset; x < this.Width; x += stripeWidth)
                {
                    // 根據位置決定顏色
                    // 這裡利用 x 的索引來決定顏色
                    int index = (int)((x + bgScrollX) / stripeWidth);
                    Color c = (index % 2 == 0) ? Color.MediumPurple : Color.HotPink;
                    
                    using (SolidBrush b = new SolidBrush(c))
                    {
                        g.FillRectangle(b, x, 0, stripeWidth, this.Height);
                    }
                }
            }

            // 繪製場景名稱 (跑馬燈效果)
            if (showSceneName)
            {
                sceneNameX -= 5; // 移動速度 (減慢)

                Font nameFont = new Font("Arial", 24, FontStyle.Bold);
                SizeF nameSize = g.MeasureString(currentScene.Name, nameFont);

                // 繪製黑色背景 (稍微擴大一點範圍)
                float padding = 10f;
                RectangleF bgRect = new RectangleF(sceneNameX - padding, 50 - padding, nameSize.Width + padding * 2, nameSize.Height + padding * 2);

                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) // 半透明黑底
                {
                    g.FillRectangle(bgBrush, bgRect);
                }

                g.DrawString(currentScene.Name, nameFont, Brushes.White, sceneNameX, 50);

                if (sceneNameX < -nameSize.Width - 100) // 移出畫面後停止繪製
                {
                    showSceneName = false;
                }
            }
        }

        // --- 輸入控制區 (Input) ---
        protected override void OnKeyDown(KeyEventArgs e) {
            // Allow Enter to start game from start menu
            if (startPanel != null && startPanel.Visible) {
                if (e.KeyCode == Keys.Enter) {
                    InitializeGame();
                }
                return; // ignore other keys while in start menu
            }

            if (isGameOver) {
                if (e.KeyCode == Keys.Enter) InitializeGame();
                return;
            }

            if (player == null) return;

            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Up)
            {
                player.Jump();
                PlaySound(SoundManager.Keys.Jump);
            }

            if (e.KeyCode == Keys.Down)
            {
                player.Duck(true);
            }
        }

        protected override void OnKeyUp(KeyEventArgs e) {
            if (player == null) return;
            if (e.KeyCode == Keys.Down)
                player.Duck(false);
        }
    }

    // 定義場景類別
    public class Scene
    {
        public string Name;
        public string[] BackgroundImages;
        public string[] GroundImages; // 新增：地板圖片陣列
        public string BGMKey; // 修改：使用 Key 而非檔名
        public int Range; // 持續距離 (分數)
        public Image[] LoadedImages; // 執行時載入的圖片
        public Image[] LoadedGroundImages; // 新增：執行時載入的地板圖片
    }
}