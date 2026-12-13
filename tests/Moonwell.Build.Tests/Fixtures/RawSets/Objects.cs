namespace Objects
{
    // A hero's field on a unit, an empty choice text and an empty name, put by their ids: in the script a Set does nothing, in a class
    // CSharp.lua leaves out and in one it compiles (a static field set in the constructor makes it run in the game).
    [Moonwell.Objects.ObjectId("h000")]
    public class Declares : Moonwell.Objects.Human.Units.Footman
    {
        public Declares()
        {
            Default.Set("uhhd", true);
            Default.Set("ucs2", "");
            Default.Set("unam", "");
        }
    }

    [Moonwell.Objects.ObjectId("h001")]
    public class Runs : Moonwell.Objects.Human.Units.Footman
    {
        public static int Made;

        public Runs()
        {
            Default.Set("uhhd", true);
            Default.Set("ucs2", "");
            Default.Set("unam", "");
            Made++;
        }
    }
}
