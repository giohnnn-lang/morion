namespace Morion.Player
{
    public partial class SkillCaster
    {
        partial void StarStaffSpent(float mpCost)
        {
            if (_player != null) _player.StarStaffCast(mpCost);
        }
    }
}
