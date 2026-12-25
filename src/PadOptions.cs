using System.Collections.Generic;
using Menu.Remix.MixedUI;
using UnityEngine;

namespace SOCDforPad
{
    internal sealed class PadOptions : OptionInterface
    {
        internal readonly Configurable<bool> VirtualStick, AutoProfile, Horizontal, Vertical, UiDisplay, HangulLeft;
        internal readonly Configurable<int> Slot, Output, JoyOutput;
        internal readonly Configurable<string> Model;
        private readonly Configurable<KeyCode>[] keys = new Configurable<KeyCode>[10];
        private static readonly Color Mint = new Color(0.45f, 0.94f, 0.79f);
        private static readonly Color Light = new Color(0.88f, 0.89f, 0.9f);
        private static readonly Color Dim = new Color(0.68f, 0.73f, 0.77f);
        private bool korean;

        internal PadOptions()
        {
            VirtualStick = config.Bind("virtualStick", true);
            AutoProfile = config.Bind("autoProfile", true);
            Output = config.Bind("vXbox", 0, new ConfigAcceptableRange<int>(0, 4));
            JoyOutput = config.Bind("vJoy", 0, new ConfigAcceptableRange<int>(0, 16));
            Model = config.Bind("padModel", "Auto");
            Slot = config.Bind("player", 1, new ConfigAcceptableRange<int>(1, 4));
            Horizontal = config.Bind("horizontal", true);
            Vertical = config.Bind("vertical", true);
            // Old test profiles enabled "overlay". Require a fresh opt-in for the HUD.
            UiDisplay = config.Bind("uiDisplay", false);
            HangulLeft = config.Bind("hangulDownLeft", false);
            string[] names = { "left", "right", "up", "down", "left2", "right2",
                "up2", "down2", "downLeft", "downRight" };
            KeyCode[] start = { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow };
            for (int i = 0; i < keys.Length; i++)
                keys[i] = config.Bind(names[i], i < 4 ? start[i] : KeyCode.None);
        }

        private string T(string ko, string en) { return korean ? ko : en; }

        private OpLabel Text(float x, float y, float width, string name, Color color, bool large = false)
        {
            return new OpLabel(new Vector2(x, y), new Vector2(width, 30), name, FLabelAlignment.Left, large)
                { color = color };
        }

        private void Toggle(OpTab tab, Configurable<bool> setting, float x, float y, float width, string label)
        {
            tab.AddItems(new OpCheckBox(setting, x, y + 3), Text(x + 34, y, width - 34, label, Light));
        }

        private OpKeyBinder Key(int i, float x, float y)
        {
            return new OpKeyBinder(keys[i], new Vector2(x, y), new Vector2(148, 32), false);
        }

        public override void Initialize()
        {
            base.Initialize();
            InGameTranslator translator = RWCustom.Custom.rainWorld.inGameTranslator;
            korean = translator != null && translator.currentLanguage == InGameTranslator.LanguageID.Korean;
            OpTab tab = new OpTab(this, T("입력", "Input"));
            OpTab devices = new OpTab(this, T("출력 장치", "Devices"));
            Tabs = new OpTab[] { tab, devices };
            AddDevices(devices);
            tab.AddItems(Text(24, 553, 355, "SOCD for Virtual Controller", Mint, true),
                Text(389, 553, 110, T("플레이어", "Player"), Light),
                new OpUpdown(Slot, new Vector2(494, 553), 80));
            Toggle(tab, VirtualStick, 24, 513, 554, T("가상 스틱 사용 (끄면 패드 버튼만 사용)", "Virtual stick (turn off for pad buttons only)"));
            Toggle(tab, AutoProfile, 24, 473, 550, T("Virtual Controller 프로필 자동 감지", "Auto-detect Virtual Controller profile"));
            Toggle(tab, Horizontal, 24, 424, 165, T("좌우 우선", "Left / Right"));
            Toggle(tab, Vertical, 207, 424, 161, T("상하 우선", "Up / Down"));
            Toggle(tab, UiDisplay, 391, 424, 198, "UI display");
            tab.AddItems(Text(24, 375, 192, T("수동 설정", "Manual mode"), Mint),
                Text(218, 375, 165, T("기본 키", "Primary key"), Mint),
                Text(409, 375, 168, T("추가 키", "Extra key"), Mint));
            string[] dirs = { T("왼쪽", "Left"), T("오른쪽", "Right"), T("위", "Up"), T("아래", "Down") };
            for (int i = 0; i < 4; i++)
            {
                float y = 333 - 45 * i;
                tab.AddItems(Text(24, y, 151, dirs[i], Light), Key(i, 218, y), Key(i + 4, 409, y));
            }
            tab.AddItems(Text(24, 151, 170, T("대각선 단축키", "Diagonal keys"), Mint),
                Text(218, 151, 163, T("왼쪽 아래", "Down-left"), Mint),
                Text(409, 151, 164, T("오른쪽 아래", "Down-right"), Mint),
                Key(8, 218, 112), Key(9, 409, 112));
            Toggle(tab, HangulLeft, 24, 65, 560, T("한/영 키도 왼쪽 아래로 사용 (Windows)", "Also use the Hangul key for down-left (Windows)"));
            tab.AddItems(Text(24, 16, 555, T("수동 키를 쓰려면 가상 스틱을 켜고 자동 감지를 끄세요.",
                "For manual keys, enable Virtual stick and turn off auto-detect."), Dim));
        }

        private void AddDevices(OpTab tab)
        {
            tab.AddItems(
                Text(24, 553, 540, "Virtual Controller", Mint, true),
                Text(24, 502, 552, T("입력 탭에서 가상 스틱과 프로필 자동 감지를 모두 켜세요.",
                    "Enable Virtual stick and auto-detect on the Input tab."), Light),
                Text(24, 424, 220, T("패드 모델", "Pad model"), Mint),
                new OpComboBox(Model, new Vector2(320, 424), 220, new string[] { "Auto", "vXbox", "vJoy" }),
                Text(24, 380, 550, T("Auto는 게임에 표시되는 장치 이름과 종류를 확인합니다.",
                    "Auto checks the name and controller type reported by the game."), Dim),
                Text(24, 346, 550, T("다른 모델로 인식되면 사용할 모델을 직접 선택하세요.",
                    "If the model is incorrect, select it above."), Dim),
                Text(24, 268, 280, "vXbox 360  (1 - 4)", Light),
                new OpUpdown(Output, new Vector2(426, 268), 114),
                Text(24, 216, 280, "vJoy  (1 - 16)", Light),
                new OpUpdown(JoyOutput, new Vector2(426, 216), 114),
                Text(24, 154, 550, T("출력 번호 0은 자동 선택입니다.", "Output number 0 selects automatically."), Mint),
                Text(24, 116, 550, T("vXbox는 활성화된 첫 장치, vJoy는 이동 키가 있는 첫 장치를 씁니다.",
                    "Auto uses the first enabled vXbox or first vJoy with movement keys."), Dim),
                Text(24, 66, 550, T("vJoy 연결 후 좌우와 상하를 한 방향씩 눌러 축 방향을 확인하세요.",
                    "For vJoy, press one direction on each axis after connecting."), Dim));
        }

        private int[] Codes(bool withHangul, params int[] indexes)
        {
            var list = new List<int>();
            foreach (int i in indexes)
            {
                KeyCode k = keys[i].Value;
                if (k == KeyCode.None) continue;
                if (k >= KeyCode.Mouse0) throw new System.ArgumentException("Select keyboard keys for virtual stick mode.");
                if (!list.Contains((int)k)) list.Add((int)k);
            }
            if (withHangul && HangulLeft.Value) list.Add(Plugin.Hangul);
            return list.ToArray();
        }

        internal KeyAxis Axis(int a)
        {
            return a == 0 ? new KeyAxis(Codes(true, 0, 4, 8), Codes(false, 1, 5, 9))
                          : new KeyAxis(Codes(true, 3, 7, 8, 9), Codes(false, 2, 6));
        }
    }
}
