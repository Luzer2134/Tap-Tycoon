// using System.Text;
// using UnityEngine;
// using UnityEngine.UI;
// using YG;
// using YG.Insides;
// using YG.Utils.LB;


// public class LeaderboardView : MonoBehaviour
// {
//     [Header("Лидерборд")]
//     [Tooltip("Должно совпадать с техническим названием в консоли Яндекса")]
//     public string nameLB = "totalCoins";
//     [Range(1, 20)] public int quantityTop = 5;     
//     [Range(1, 10)] public int quantityAround = 3;   

//     [Header("Тексты (UI → Legacy → Text)")]
//     public Text listText;    
//     public Text myPlaceText;  

//     [Header("Оформление")]
//     public string youColor = "#FFD34D";

//     private LBData last;
//     private bool hasData = false;

//     private void OnEnable()
//     {
//         if (listText == null)
//             Debug.LogWarning("[LeaderboardView] Не указан List Text — таблица не сможет ничего показать.");

//         YG2.onGetLeaderboard += OnData;
//         Loc.Changed += Render;
//         Render();
//     }

//     private void OnDisable()
//     {
//         YG2.onGetLeaderboard -= OnData;
//         Loc.Changed -= Render;
//     }

//     public void Request()
//     {
//         if (!YG2.isSDKEnabled) return;
//         YG2.GetLeaderboard(nameLB, quantityTop, quantityAround, "nonePhoto");
//     }

//     private void OnData(LBData data)
//     {
//         if (data.technoName != nameLB) return;

//         last = data;
//         hasData = true;
//         Render();
//     }

//     private void Render()
//     {
//         if (listText == null) return;

//         if (!hasData || last.players == null || last.players.Length == 0)
//         {
//             listText.text = Loc.T("lb_no_data");
//             if (myPlaceText != null) myPlaceText.text = "";
//             return;
//         }

//         var sb = new StringBuilder();
//         int myRank = -1;
//         int prevRank = 0;
//         string myId = YG2.player.id;

//         foreach (var p in last.players)
//         {

//             if (prevRank > 0 && p.rank - prevRank > 1) sb.AppendLine("...");
//             prevRank = p.rank;

//             bool me = p.uniqueID == myId;
//             if (me) myRank = p.rank;

//             string line = p.rank + ". " + DisplayName(p.name, me, p.rank) + "   " + p.score;
//             if (me) line = "<color=" + youColor + ">" + line + "</color>";

//             sb.AppendLine(line);
//         }

//         listText.text = sb.ToString();

//         if (myPlaceText != null)
//             myPlaceText.text = myRank > 0
//                 ? Loc.T("lb_your_place") + " " + myRank
//                 : Loc.T("lb_not_ranked");
//     }

//     private static string DisplayName(string name, bool me, int rank)
//     {
//         if (string.IsNullOrWhiteSpace(name) || name == InfoYG.ANONYMOUS)
//             return me ? Loc.T("lb_you") : Loc.T("lb_player") + " " + rank;

//         return name.Replace("<", "").Replace(">", "");
//     }
// }

using System.Text;
using UnityEngine;
using UnityEngine.UI;
using YG;
using YG.Insides;
using YG.Utils.LB;

/// Таблица рейтинга: заменяет компонент LeaderboardYG.
/// Использует обычный Legacy Text (он без проблем показывает любые имена игроков).
public class LeaderboardView : MonoBehaviour
{
    [Header("Лидерборд")]
    [Tooltip("Должно совпадать с техническим названием в консоли Яндекса")]
    public string nameLB = "totalCoins";
    [Range(1, 20)] public int quantityTop = 5;       // сколько лучших показывать
    [Range(1, 10)] public int quantityAround = 3;    // сколько игроков вокруг вас

    [Header("Тексты (UI → Legacy → Text)")]
    public Text listText;      // список игроков
    public Text myPlaceText;   // «Ваше место: N» (необязательно)

    [Header("Оформление")]
    public string youColor = "#FFD34D";

    private LBData last;
    private bool hasData = false;

    private void OnEnable()
    {
        if (listText == null)
            Debug.LogWarning("[LeaderboardView] Не указан List Text — таблица не сможет ничего показать.");

        YG2.onGetLeaderboard += OnData;
        Loc.Changed += Render;
        Render();
    }

    private void OnDisable()
    {
        YG2.onGetLeaderboard -= OnData;
        Loc.Changed -= Render;
    }

    public void Request()
    {
        if (!YG2.isSDKEnabled) return;
        YG2.GetLeaderboard(nameLB, quantityTop, quantityAround, "nonePhoto");
    }

    private void OnData(LBData data)
    {
        if (data.technoName != nameLB) return;

        last = data;
        hasData = true;
        Render();
    }

    private void Render()
    {
        if (listText == null) return;

        if (!hasData || last.players == null || last.players.Length == 0)
        {
            listText.text = Loc.T("lb_no_data");
            if (myPlaceText != null) myPlaceText.text = "";
            return;
        }

        var sb = new StringBuilder();
        int myRank = -1;
        int prevRank = 0;
        string myId = YG2.player.id;

        foreach (var p in last.players)
        {
            // Разрыв между топом и блоком «вокруг вас»
            if (prevRank > 0 && p.rank - prevRank > 1) sb.AppendLine("...");
            prevRank = p.rank;

            bool me = p.uniqueID == myId;
            if (me) myRank = p.rank;

            string line = p.rank + ". " + DisplayName(p.name, me, p.rank) + "   " + p.score;
            if (me) line = "<color=" + youColor + ">" + line + "</color>";

            sb.AppendLine(line);
        }

        listText.text = sb.ToString();

        if (myPlaceText != null)
            myPlaceText.text = myRank > 0
                ? Loc.T("lb_your_place") + " " + myRank
                : Loc.T("lb_not_ranked");
    }

    private static string DisplayName(string name, bool me, int rank)
    {
        if (string.IsNullOrWhiteSpace(name) || name == InfoYG.ANONYMOUS)
            return me ? Loc.T("lb_you") : Loc.T("lb_player") + " " + rank;

        // Убираем символы, которые Text может принять за разметку
        return name.Replace("<", "").Replace(">", "");
    }
}