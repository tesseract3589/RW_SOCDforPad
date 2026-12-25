using System.Collections.Generic;
using Menu.Remix.MixedUI;
using UnityEngine;

namespace SOCDforPad
{
    internal sealed class PadOptions : OptionInterface
    {
        internal readonly Configurable<bool> VirtualStick, Horizontal, Vertical, Overlay, HangulLeft;
        internal readonly Configurable<int> Slot;
        private readonly Configurable<KeyCode>[] keys = new Configurable<KeyCode>[10];
        private static readonly Color Mint = new Color(0.45f, 0.94f, 0.79f);
        private static readonly Color Light = new Color(0.88f, 0.89f, 0.9f);
        private static readonly Color Dim = new Color(0.68f, 0.73f, 0.77f);
        private bool korean;

        internal PadOptions()
        {
            VirtualStick = config.Bind("virtualStick", true);
            Slot = config.Bind("player", 1, new ConfigAcceptableRange<int>(1, 4));
            Horizontal = config.Bind("horizontal", true);
            Vertical = config.Bind("vertical", true);
            Overlay = config.Bind("overlay", false);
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
            Tabs = new OpTab[] { tab };
            tab.AddItems(Text(24, 553, 355, "SOCD for Pad", Mint, true),
                Text(389, 553, 110, T("플레이어", "Player"), Light),
                new OpUpdown(Slot, new Vector2(494, 553), 80));
            Toggle(tab, VirtualStick, 24, 505, 550, T("가상 스틱을 조작하는 키보드 입력 사용", "Use keyboard keys that drive a virtual stick"));
            tab.AddItems(Text(58, 477, 524, T("독립된 패드 버튼을 방향에 할당했다면 위 항목을 끄세요.",
                "Turn this off for separate pad buttons mapped to directions."), Dim));
            Toggle(tab, Horizontal, 24, 434, 165, T("좌우 우선", "Left / Right"));
            Toggle(tab, Vertical, 207, 434, 161, T("상하 우선", "Up / Down"));
            Toggle(tab, Overlay, 391, 434, 198, T("입력 표시", "Show input"));
            tab.AddItems(Text(24, 375, 192, T("가상 스틱", "Virtual stick"), Mint),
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
            tab.AddItems(Text(24, 16, 555, T("가상 패드에 지정한 원래 키를 선택하세요. 같은 순간에 누르면 중립입니다.",
                "Match the keys in your mapper. Simultaneous presses give neutral."), Dim));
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
