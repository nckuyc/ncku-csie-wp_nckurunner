using System;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace NCKURunner
{
    public class SoundManager
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string strCommand, StringBuilder strReturn, int iReturnLength, IntPtr hwndCallback);

        private string currentBgmAlias = "bgm";
        private Dictionary<string, string> soundLibrary = new Dictionary<string, string>();
        private string basePath;

        // 定義音效 Key 常數，方便外部呼叫
        public static class Keys
        {
            public const string Jump = "Jump";
            public const string Squat = "Squat"; // 新增：蹲下音效 Key
            public const string Die = "Die";
            public const string Collect = "Collect";
            
            // BGM Keys
            public const string BGM_Lobby = "BGM_Lobby"; // 新增：大廳 BGM Key
            public const string BGM_Day = "BGM_Day";
            public const string BGM_Night = "BGM_Night";
            public const string BGM_Special = "BGM_Special";
            public const string BGM_Death = "BGM_Death"; // 新增：死亡 BGM Key
        }

        public SoundManager(string assetsPath)
        {
            this.basePath = assetsPath;
            InitializeLibrary();
        }

        //在此處統一管理音效檔名
        private void InitializeLibrary()
        {
            // SFX
            soundLibrary.Add(Keys.Jump, "jump.mp3");
            soundLibrary.Add(Keys.Squat, "sneak.mp3"); // 暫時使用 jump.mp3 作為蹲下音效 (若有 squat.mp3 可替換)
            soundLibrary.Add(Keys.Die, "die.mp3");
            soundLibrary.Add(Keys.Collect, "collect.mp3");

            // BGM
            soundLibrary.Add(Keys.BGM_Lobby, "lobby.mp3"); // 暫時使用 bgm3.mp3 作為大廳音樂
            soundLibrary.Add(Keys.BGM_Day, "bgm1.mp3");
            soundLibrary.Add(Keys.BGM_Night, "bgm2.mp3");
            soundLibrary.Add(Keys.BGM_Special, "bgm3.mp3");
            soundLibrary.Add(Keys.BGM_Death, "GameOver.mp3"); // 新增：死亡 BGM
            // 可以根據需要增加更多
        }

        public void Play(string key)
        {
            if (soundLibrary.ContainsKey(key))
            {
                string fullPath = Path.Combine(basePath, soundLibrary[key]);
                PlaySFX(fullPath);
            }
        }

        public void PlayBGMByKey(string key, bool repeat = true)
        {
            if (soundLibrary.ContainsKey(key))
            {
                string fullPath = Path.Combine(basePath, soundLibrary[key]);
                PlayBGM(fullPath, repeat);
            }
        }

        private void PlayBGM(string filePath, bool repeat)
        {
            if (!File.Exists(filePath)) return;

            StopBGM();

            string command = $"open \"{filePath}\" type mpegvideo alias {currentBgmAlias}";
            mciSendString(command, null, 0, IntPtr.Zero);

            command = repeat ? $"play {currentBgmAlias} repeat" : $"play {currentBgmAlias}";
            mciSendString(command, null, 0, IntPtr.Zero);
        }

        public void StopBGM()
        {
            string command = $"close {currentBgmAlias}";
            mciSendString(command, null, 0, IntPtr.Zero);
        }

        private void PlaySFX(string filePath)
        {
            if (!File.Exists(filePath)) return;

            // 使用 SoundPlayer 播放短音效 (僅支援 WAV)
            if (filePath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using (System.Media.SoundPlayer player = new System.Media.SoundPlayer(filePath))
                    {
                        player.Play();
                    }
                }
                catch { }
            }
            else
            {
                // 若是 MP3 音效，使用 mciSendString (需產生唯一 alias 以支援多重播放)
                string alias = "sfx_" + Guid.NewGuid().ToString("N");
                string command = $"open \"{filePath}\" type mpegvideo alias {alias}";
                mciSendString(command, null, 0, IntPtr.Zero);
                
                command = $"play {alias}"; // 不 repeat
                mciSendString(command, null, 0, IntPtr.Zero);
            }
        }
    }
}
