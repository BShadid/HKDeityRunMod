using ItemChanger;
using ItemChanger.UIDefs;

namespace BorrowedLight.Challenges
{
    /// <summary>The prize at the end of a challenge course: taking it clears the course.</summary>
    public class ChallengeToken : AbstractItem
    {
        public string side;

        public static ChallengeToken Make(string side) => new ChallengeToken
        {
            name = $"BorrowedLight_Token_{side}",
            side = side,
            UIDef = new MsgUIDef
            {
                name = new BoxedString("Mark of the Course"),
                shopDesc = new BoxedString("Proof the course was run, start to finish."),
                sprite = new ItemChangerSprite("ShopIcons.Geo"),
            },
        };

        public override void GiveImmediate(GiveInfo info) => ChallengeRun.Finish(side);
    }
}
