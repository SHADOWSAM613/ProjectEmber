namespace Ember {
    public static class ForgeRules {
        public const int Cash=24;
        public static int Arc(int maxHp)=>maxHp>=180?40:15;
        public static int Incoming(int damage,bool challenge)=>challenge?damage+(damage+3)/4:damage;
    }
}
