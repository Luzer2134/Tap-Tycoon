using System;
using System.Collections.Generic;
using UnityEngine;
using YG;


public static class Loc
{
    public static event Action Changed;

    private static string lang;

    public static string Lang
    {
        get
        {
            if (lang == null) Detect();
            return lang;
        }
    }


    private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {

        { "play",          new[] { "Играть", "Play" } },
        { "settings",      new[] { "Настройки", "Settings" } },
        { "shop",          new[] { "Магазин", "Shop" } },
        { "pause",         new[] { "Пауза", "Pause" } },
        { "achievements",  new[] { "Достижения", "Achievements" } },
        { "missions",      new[] { "Миссии", "Missions" } },
        { "about",         new[] { "Об игре", "About" } },
        { "main_menu",     new[] { "В главное меню", "Main menu" } },
        { "close",         new[] { "Закрыть", "Close" } },
        { "language",      new[] { "Язык: русский", "Language: English" } },
        { "tutorial",      new[] { "Обучение", "How to play" } },
        { "got_it",        new[] { "Понятно", "Got it" } },

        { "buy",           new[] { "Купить", "Buy" } },
        { "equip",         new[] { "Надеть", "Equip" } },
        { "unequip",       new[] { "Снять", "Unequip" } },


        { "leaderboard",   new[] { "Рейтинг", "Leaderboard" } },
        { "lb_login_hint", new[] { "Войдите через Яндекс, чтобы попасть в рейтинг", "Sign in with Yandex to join the leaderboard" } },
        { "login",         new[] { "Войти", "Sign in" } },
        { "lb_no_data",    new[] { "Пока нет данных", "No data yet" } },
        { "lb_your_place", new[] { "Ваше место:", "Your rank:" } },
        { "lb_not_ranked", new[] { "Вас пока нет в рейтинге", "You are not ranked yet" } },
        { "lb_you",        new[] { "Вы", "You" } },
        { "lb_player",     new[] { "Игрок", "Player" } },

  
        { "m_clicks",      new[] { "Сделай {0} кликов", "Tap {0} times" } },
        { "m_coins",       new[] { "Заработай {0} монет", "Earn {0} coins" } },
        { "m_upgrades",    new[] { "Купи улучшений: {0}", "Buy {0} upgrades" } },
        { "m_ads",         new[] { "Посмотри рекламу: {0}", "Watch {0} ads" } },
        { "m_minutes",     new[] { "Проведи в игре {0} мин", "Play for {0} min" } },
        { "m_daily",       new[] { "Забери ежедневную награду", "Claim the daily reward" } },
        { "m_claimed",     new[] { "Получено", "Claimed" } },
        { "m_spend",       new[] { "Потрать монет: {0}", "Spend {0} coins" } },
        { "m_auto",        new[] { "Улучшения автокликера: {0}", "Auto-clicker upgrades: {0}" } },
        { "m_skins",       new[] { "Купи наряды: {0}", "Buy {0} outfits" } },
        { "m_missions",    new[] { "Выполни миссий: {0}", "Complete {0} missions" } },


        { "offline_title", new[] { "С возвращением!", "Welcome back!" } },
        { "offline_away",  new[] { "Вас не было", "You were away" } },
        { "h_short",       new[] { "ч", "h" } },
        { "min_short",     new[] { "мин", "min" } },

        { "tutorial_title", new[] { "Как играть", "How to play" } },
        { "tutorial_text",  new[] {
            "Нажимай на героя, чтобы зарабатывать монеты.\n\n" +
            "Покупай улучшения клика и автокликер, чтобы доход рос.\n\n" +
            "Улучшай игру, чтобы открывать новые уровни.\n\n" +
            "Выполняй миссии и достижения и забирай ежедневную награду.\n\n" +
            "Рекламные бонусы дают x2 доход и бесплатный автодоход на 1 минуту.",

            "Tap the hero to earn coins.\n\n" +
            "Buy click and auto-clicker upgrades to grow your income.\n\n" +
            "Keep upgrading to unlock new levels.\n\n" +
            "Complete missions and achievements and claim your daily reward.\n\n" +
            "Ad bonuses give you x2 income and free auto income for 1 minute." } },

        { "daily_title",   new[] { "Ежедневная награда", "Daily reward" } },
        { "claim",         new[] { "Забрать", "Claim" } },
        { "claim_x2",      new[] { "Забрать x2", "Claim x2" } },
        { "bonus_ad",      new[] { "Бонус за рекламу", "Ad bonus" } },

  
        { "level_short",   new[] { "Ур.", "Lv." } },
        { "per_sec",       new[] { "/сек", "/sec" } },
        { "day",           new[] { "День", "Day" } },
        { "got",           new[] { "получено", "unlocked" } },
        { "locked",        new[] { "не открыто", "locked" } },
        { "income",        new[] { "доход", "income" } },
        { "boost_auto",    new[] { "Автодоход", "Auto income" } },
    };


    public static string T(string key)
    {
        if (table.TryGetValue(key, out var v))
            return Lang == "en" ? v[1] : v[0];

        Debug.LogWarning("[Loc] Нет ключа: " + key);
        return key;
    }


    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }


    public static string Pick(string ru, string en)
    {
        return Lang == "en" && !string.IsNullOrEmpty(en) ? en : ru;
    }


    private static void Detect()
    {
        string saved = YG2.isSDKEnabled ? YG2.saves.uiLang : "";
        lang = (saved == "ru" || saved == "en") ? saved : AutoLang();
    }

    private static string AutoLang()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Russian:
            case SystemLanguage.Ukrainian:
            case SystemLanguage.Belarusian:
                return "ru";
            default:
                return "en";
        }
    }


    public static void Reload()
    {
        string old = lang;
        lang = null;
        Detect();
        if (old != lang) Changed?.Invoke();
    }

    public static void Set(string newLang)
    {
        lang = newLang;

        if (YG2.isSDKEnabled)
        {
            YG2.saves.uiLang = newLang;
            GameStats.MarkDirty();
            GameStats.Flush(true);
        }

        Changed?.Invoke();
    }

    public static void Toggle()
    {
        Set(Lang == "ru" ? "en" : "ru");
    }
}