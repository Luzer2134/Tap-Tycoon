using System.Collections.Generic;


namespace YG
{
    public partial class SavesYG
    {
        public int autoLevel = 0;

        public long walletCoins = 0;
        public bool walletMigrated = false;
        public long lastSeenUnix = 0;

        public long lifetimeCoins = 0;

        public int totalClicks = 0;
        public long totalCoinsEarned = 0;
        public int upgradesBought = 0;
        public int playerLevel = 0;

        public List<string> achievements = new List<string>();

        public long dailyLastClaim = 0;  
        public int dailyStreak = 0;

        public int missionDay = 0;      
        public int dailyClicks = 0;
        public long dailyCoins = 0;
        public int dailyUpgrades = 0;
        public bool m1Claimed = false;
        public bool m2Claimed = false;
        public bool m3Claimed = false;

        public int dailyAds = 0;           
        public int dailyRewardClaims = 0; 
        public int dailySeconds = 0;     
        public long dailySpent = 0;        
        public int dailyAutoUpgrades = 0;   
        public int dailySkins = 0;          
        public int missionClaimedMask = 0;  
        public long dailyPower = 0;         

        public string uiLang = "";
        public bool tutorialSeen = false;

        public int totalAds = 0;      
        public int visitStreak = 0;    
        public int lastVisitDay = 0;   

        public List<string> ownedSkins = new List<string>();
        public List<string> equippedSkins = new List<string>();

        public long boostX2End = 0;
        public long boostAutoEnd = 0;
    }
}