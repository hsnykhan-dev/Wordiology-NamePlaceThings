========================================
   RANK BADGE SYSTEM - QUICK START
========================================

OVERVIEW:
---------
The Rank Badge System automatically displays different badge images for each rank tier and level.
It uses a ScriptableObject database to map each rank to a unique sprite.

CURRENT STATUS:
---------------
✓ RankBadgeDatabase.cs script created
✓ Database asset created at: /Assets/Resources/RankBadgeDatabase.asset
✓ MainMenuManager updated to display badges
✓ XPRankDisplay updated to show badges
✓ Main Menu scene wired up
✓ All scripts compile without errors

TEMPORARY SETUP:
----------------
⚠️ Currently, ALL rank badges use the same placeholder sprite:
   /Assets/Resources/Icons/New/Icons/RankBadge.png

TO-DO:
------
1. Create 18 unique badge sprites (6 tiers × 3 ranks each)
2. Organize sprites in /Assets/Sprites/RankBadges/ (recommended)
3. Assign sprites to RankBadgeDatabase asset in Resources folder
4. Validate database using the Inspector button

HOW TO ASSIGN BADGES:
---------------------
1. In Unity, navigate to: /Assets/Resources/RankBadgeDatabase.asset
2. Select the asset in Project window
3. In Inspector, you'll see 19 sprite fields:
   
   ROOKIE TIER:
   - Rookie Bronze  → Assign bronze badge sprite
   - Rookie Silver  → Assign silver badge sprite
   - Rookie Gold    → Assign gold badge sprite
   
   AMATEUR TIER:
   - Amateur Bronze
   - Amateur Silver
   - Amateur Gold
   
   PRO TIER:
   - Pro Bronze
   - Pro Silver
   - Pro Gold
   
   EXPERT TIER:
   - Expert Bronze
   - Expert Silver
   - Expert Gold
   
   MASTER TIER:
   - Master Bronze
   - Master Silver
   - Master Gold
   
   CHAMPION TIER:
   - Champion Bronze
   - Champion Silver
   - Champion Gold
   
   DEFAULT:
   - Default Badge  → Fallback if a badge is missing

4. Click "Validate Database" button to check for missing badges
5. Click "Generate Badge Naming Guide" for naming suggestions

RANK SYSTEM BREAKDOWN:
----------------------
ROOKIE    (0-499 XP):    Bronze (0-99), Silver (100-299), Gold (300-499)
AMATEUR   (500-1499):    Bronze (500-799), Silver (800-1199), Gold (1200-1499)
PRO       (1500-2999):   Bronze (1500-1999), Silver (2000-2599), Gold (2600-2999)
EXPERT    (3000-4999):   Bronze (3000-3599), Silver (3600-4399), Gold (4400-4999)
MASTER    (5000-6999):   Bronze (5000-5699), Silver (5700-6399), Gold (6400-6999)
CHAMPION  (7000-8999):   Bronze (7000-7699), Silver (7700-8399), Gold (8400-8999)

WHERE BADGES ARE DISPLAYED:
---------------------------
✓ Main Menu header (rank medal section)
✓ Result screens (Win/Lose/Draw overlays)
✓ Any UI using XPRankDisplay component

AUTOMATIC UPDATES:
------------------
✓ Badge automatically changes when player ranks up
✓ Loads from Resources folder on scene start
✓ Event-driven system keeps UI synchronized

BADGE IMAGE SPECS:
------------------
- Format: PNG with transparency
- Size: 256x256 or 512x512 pixels recommended
- Import as Sprite (2D and UI)
- Use clear visual hierarchy:
  * Bronze: Copper/brown metallic
  * Silver: Light gray metallic shine
  * Gold: Bright gold/yellow metallic
- Increase visual complexity per tier

TESTING:
--------
1. Play a match to gain XP
2. Check Main Menu - badge should update
3. Observe rank-up animation on result screen
4. Verify badge changes match the rank

TROUBLESHOOTING:
----------------
Q: Badge not showing?
A: Check that rankBadgeImage is assigned in MainMenuManager

Q: Same badge for all ranks?
A: Assign unique sprites to RankBadgeDatabase asset

Q: Console warnings about missing badges?
A: Some sprite slots in the database are empty - assign sprites

Q: Database not found error?
A: Ensure RankBadgeDatabase.asset is in /Assets/Resources/ folder

FILES MODIFIED:
---------------
CREATED:
- /Assets/Scripts/RankBadgeDatabase.cs
- /Assets/Scripts/Editor/RankBadgeDatabaseValidator.cs
- /Assets/Resources/RankBadgeDatabase.asset

UPDATED:
- /Assets/Scripts/MainMenuManager.cs (added badge image reference + logic)
- /Assets/Scripts/XPRankDisplay.cs (added badge image reference + logic)
- /Assets/Scenes/Main Menu.unity (wired rankBadgeImage reference)

========================================
   Need help? Check the Console logs!
========================================
