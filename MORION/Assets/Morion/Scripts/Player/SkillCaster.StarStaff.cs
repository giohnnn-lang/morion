using Morion.Player;

namespace Morion
{
    // GEAR_STARSTAFF: after a skill's mana is spent, her star staff may give part of it back (PlayerController.StarStaff).
    public partial class SkillCaster
    {
        partial void StarStaffSpent(float mpCost)
        {
            if (_player != null) _player.StarStaffCast(mpCost);
        }
    }
}
