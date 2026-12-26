namespace Ember
{
    // Route 0 keeps the normal random opening. The others only select an RNG seed.
    public static class TrialRoutes
    {
        public static int Seed(int index){
            switch(index){
                case 1:return 16023;
                case 2:return 16014;
                case 3:return 16008;
                default:throw new System.ArgumentOutOfRangeException(nameof(index));
            }
        }
        public static string Name(int index){
            switch(index){
                case 1:return "双生纸偶";
                case 2:return "提线刀客";
                case 3:return "替身武生";
                default:return "自由试炼";
            }
        }
        public static string Hint(int index){
            switch(index){
                case 1:return "留影纸 → 双生剪   ·   轻击留影，半秒内拉开 3 至 8 米连线斩";
                case 2:return "提线轴 → 迅捷之锋   ·   翻滚留钉，让第三次轻击从钉位穿过敌群";
                case 3:return "替身面 → 背水一战   ·   滚过攻击多得一票，按 F 押给反击";
                default:return "闯过五座厅堂，集齐五件遗物，挑战灰烬摄政王。";
            }
        }
    }
}
