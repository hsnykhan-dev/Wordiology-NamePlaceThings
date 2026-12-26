using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(RankBadgeDatabase))]
public class RankBadgeDatabaseValidator : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox("💡 TIP: Each tier has 3 ranks (Bronze, Silver, Gold). Assign unique badge sprites for all 18 combinations for the best visual experience.", MessageType.Info);
        
        EditorGUILayout.Space(5);
        
        RankBadgeDatabase database = (RankBadgeDatabase)target;
        
        if (GUILayout.Button("🔍 Validate Database", GUILayout.Height(30)))
        {
            database.ValidateDatabase();
        }
        
        EditorGUILayout.Space(5);
        
        if (GUILayout.Button("📝 Generate Badge Naming Guide", GUILayout.Height(25)))
        {
            ShowBadgeNamingGuide();
        }
    }
    
    private void ShowBadgeNamingGuide()
    {
        string guide = @"
=== RANK BADGE NAMING GUIDE ===

Recommended badge sprite names:

ROOKIE TIER (0-499 XP):
  • RookieBronze.png   (0-99 XP)
  • RookieSilver.png   (100-299 XP)
  • RookieGold.png     (300-499 XP)

AMATEUR TIER (500-1499 XP):
  • AmateurBronze.png  (500-799 XP)
  • AmateurSilver.png  (800-1199 XP)
  • AmateurGold.png    (1200-1499 XP)

PRO TIER (1500-2999 XP):
  • ProBronze.png      (1500-1999 XP)
  • ProSilver.png      (2000-2599 XP)
  • ProGold.png        (2600-2999 XP)

EXPERT TIER (3000-4999 XP):
  • ExpertBronze.png   (3000-3599 XP)
  • ExpertSilver.png   (3600-4399 XP)
  • ExpertGold.png     (4400-4999 XP)

MASTER TIER (5000-6999 XP):
  • MasterBronze.png   (5000-5699 XP)
  • MasterSilver.png   (5700-6399 XP)
  • MasterGold.png     (6400-6999 XP)

CHAMPION TIER (7000-8999 XP):
  • ChampionBronze.png (7000-7699 XP)
  • ChampionSilver.png (7700-8399 XP)
  • ChampionGold.png   (8400-8999 XP)

RECOMMENDED FOLDER STRUCTURE:
/Assets/Sprites/RankBadges/
  /Rookie/
  /Amateur/
  /Pro/
  /Expert/
  /Master/
  /Champion/

DESIGN TIPS:
  • Size: 256x256 or 512x512 pixels
  • Format: PNG with transparency
  • Bronze: Copper/brown tones
  • Silver: Light gray metallic
  • Gold: Bright gold/yellow
  • Increase visual complexity per tier
";
        
        Debug.Log($"<color=cyan>{guide}</color>");
        EditorUtility.DisplayDialog("Rank Badge Naming Guide", "Badge naming guide has been printed to the Console!", "Got it!");
    }
}
