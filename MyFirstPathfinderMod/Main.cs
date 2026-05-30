using System;
using System.Reflection;
using UnityModManagerNet; 
//using UnityModManager = UnityModManagerNet.UnityModManager;

namespace MyFirstPathfinderMod
{
    public static class Main
    {
        // Хранилище для логгера, чтобы вызывать его из любого места нашего мода
        public static UnityModManager.ModEntry.ModLogger Logger;
        public static bool Enabled;

        // Точка входа, которую UMM найдет по нашей инструкции из Info.json
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            // Инициализируем логгер префиксом нашего мода
            Logger = modEntry.Logger;

            // Привязываем событие переключения ползунка Вкл/Выкл в меню UMM (Ctrl+F10)
            modEntry.OnToggle = OnToggle;

            Logger.Log("Привет, Мир! Мод для Pathfinder: WotR успешно запущен!");
            return true;
        }

        // Логика, которая срабатывает, когда игрок включает или выключает мод в меню
        public static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            // Защита: если состояние не изменилось, ничего не делаем
            if (Enabled == value) return true;
            
            Enabled = value;

            if (Enabled)
            {
                Logger.Log("Мод активирован пользователем.");
                // Здесь в будущем будет активация патчей Harmony
            }
            else
            {
                Logger.Log("Мод деактивирован пользователем.");
                // Здесь в будущем будет отключение патчей Harmony
            }

            return true;
        }
    }
}