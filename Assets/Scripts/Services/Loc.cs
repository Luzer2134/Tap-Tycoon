using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

/// Простая локализация RU/EN.
/// Язык хранится в облачном сохранении. Пока игрок сам не выбрал язык — определяется по языку браузера.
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

    // ---------- Таблица строк: ключ -> {ru, en} ----------
    // Чтобы добавить текст: допишите строку сюда и повесьте LocalizedText с этим ключом на TMP-текст.
    private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        // Меню и кнопки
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

        // Магазин скинов
        { "buy",           new[] { "Купить", "Buy" } },
        { "equip",         new[] { "Надеть", "Equip" } },
        { "unequip",       new[] { "Снять", "Unequip" } },

        // Рейтинг
        { "leaderboard",   new[] { "Рейтинг", "Leaderboard" } },
        { "lb_login_hint", new[] { "Войдите через Яндекс, чтобы попасть в рейтинг", "Sign in with Yandex to join the leaderboard" } },
        { "login",         new[] { "Войти", "Sign in" } },
        { "lb_no_data",    new[] { "Пока нет данных", "No data yet" } },
        { "lb_your_place", new[] { "Ваше место:", "Your rank:" } },
        { "lb_not_ranked", new[] { "Вас пока нет в рейтинге", "You are not ranked yet" } },
        { "lb_loading",    new[] { "Загрузка…", "Loading…" } },
        { "lb_you",        new[] { "Вы", "You" } },
        { "lb_player",     new[] { "Игрок", "Player" } },

        // Ежедневные миссии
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

        // Доход в офлайне
        { "offline_title", new[] { "С возвращением!", "Welcome back!" } },
        { "offline_away",  new[] { "Вас не было", "You were away" } },
        { "h_short",       new[] { "ч", "h" } },
        { "min_short",     new[] { "мин", "min" } },

        // Обучение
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

        // Ежедневная награда и бонусы
        { "daily_title",   new[] { "Ежедневная награда", "Daily reward" } },
        { "claim",         new[] { "Забрать", "Claim" } },
        { "claim_x2",      new[] { "x2 за рекламу", "x2 for an ad" } },
        { "bonus_ad",      new[] { "Смотреть рекламу: бонус", "Watch an ad: bonus" } },
        { "ad_bonus_label", new[] { "Смотреть рекламу: +{0} монет", "Watch an ad: +{0} coins" } },
        { "boost_x2_ad",   new[] { "Реклама: x{0} доход", "Ad: x{0} income" } },
        { "boost_auto_ad", new[] { "Реклама: автодоход", "Ad: auto income" } },

        // Строки, которые формирует код
        { "level_short",   new[] { "Ур.", "Lv." } },
        { "per_sec",       new[] { "/сек", "/sec" } },
        { "day",           new[] { "День", "Day" } },
        { "got",           new[] { "Получено", "Unlocked" } },
        { "locked",        new[] { "Не открыто", "Locked" } },
        { "ach_done",      new[] { "Выполнено {0} из {1}", "Completed {0} of {1}" } },
        { "daily_claim",   new[] { "Забрать награду", "Claim reward" } },
        { "daily_claimed", new[] { "Награда получена", "Reward claimed" } },
        { "income",        new[] { "доход", "income" } },
        { "boost_auto",    new[] { "Автодоход", "Auto income" } },
    };

    // ---------- Получение строк ----------
    public static string T(string key)
    {
        if (table.TryGetValue(key, out var v))
            return Lang == "en" ? v[1] : v[0];

        Debug.LogWarning("[Loc] Нет ключа: " + key);
        return key;
    }

    // Строка с подстановкой: Loc.F("m_clicks", 100) -> «Сделай 100 кликов»
    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    // Для текстов, которые заданы в Inspector (название ачивки, уровня): русский + английский вариант
    public static string Pick(string ru, string en)
    {
        return Lang == "en" && !string.IsNullOrEmpty(en) ? en : ru;
    }

    // ---------- Выбор языка ----------
    private static void Detect()
    {
        string saved = YG2.isSDKEnabled ? YG2.saves.uiLang : "";
        lang = (saved == "ru" || saved == "en") ? saved : AutoLang();
    }

    // Требование Яндекса (п. 2.14): язык по умолчанию определяется через SDK.
    // Язык SDK доступен как YG2.lang, когда в проекте импортирован модуль Localization
    // (плагин сам включает символ Localization_yg). Без модуля берётся язык браузера.
    private static string SdkLanguage()
    {
#if Localization_yg
        return YG2.isSDKEnabled ? YG2.lang : null;
#else
        return null;
#endif
    }

    private static string AutoLang()
    {
        string sdk = SdkLanguage();
        if (!string.IsNullOrEmpty(sdk))
        {
            switch (sdk)
            {
                case "ru": case "be": case "uk": case "kk": case "uz":
                case "ky": case "tg": case "tk": case "az": case "hy":
                    return "ru";
                default:
                    return "en";
            }
        }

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

    // Вызывается, когда SDK отдал сохранённые данные (язык мог прийти из облака)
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