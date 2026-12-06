using UnityEngine;
using UnityEngine.UI;
using YG;


[RequireComponent(typeof(Button))]
public class AdBonusButton : MonoBehaviour
{
    [Tooltip("Любой id — нужен только для статистики в консоли Яндекса")]
    public string rewardId = "bonus_coins";

    [Tooltip("Минимальная награда")]
    public int minReward = 500;

    [Tooltip("Награда = доход в секунду × это число (но не меньше minReward)")]
    public int secondsOfIncome = 120;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        YG2.RewardedAdvShow(rewardId, GiveReward);
    }

    private void GiveReward()
    {
        var game = ClickerGame.Instance;
        if (game == null) return;

        game.AddCoins(System.Math.Max((long)minReward, game.CoinsPerSecond * secondsOfIncome));
    }
}
