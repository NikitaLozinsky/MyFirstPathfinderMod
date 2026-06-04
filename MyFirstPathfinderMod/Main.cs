using System;
using System.Reflection;
using UnityModManagerNet;
using HarmonyLib; // Добавили пространство имен Harmony

namespace MyFirstPathfinderMod
{
    public static class Main
    {
        public static UnityModManager.ModEntry.ModLogger Logger;
        public static bool Enabled;
        private static Harmony m_Harmony; // Хранилище для нашего экземпляра Harmony

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Logger = modEntry.Logger;
            
            // Инициализируем Harmony уникальным идентификатором нашего мода
            m_Harmony = new Harmony(modEntry.Info.Id);

            modEntry.OnToggle = OnToggle;

            Logger.Log("Мод MyFirstPathfinderMod успешно загружен движком!");
            return true;
        }

        public static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (Enabled == value) return true;
            
            Enabled = value;

            if (Enabled)
            {
                Logger.Log("Мод активирован. Применяем Harmony-патчи...");
                try
                {
                    // Находим все классы с атрибутом [HarmonyPatch] в нашем моде и активируем их
                    m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
                    Logger.Log("Все патчи успешно применены!");
                }
                catch (Exception ex)
                {
                    Logger.Log($"Критическая ошибка при применении патчей: {ex}");
                }
            }
            else
            {
                Logger.Log("Мод деактивирован. Снимаем Harmony-патчи...");
                // Отключаем только наши патчи, чтобы не сломать чужие моды
                m_Harmony.UnpatchAll(modEntry.Info.Id);
            }

            return true;
        }
    }

	// Указываем Harmony, какой класс и метод игры мы хотим "вскрыть"
    [HarmonyPatch(typeof(Kingmaker.Blueprints.JsonSystem.BlueprintsCache), "Init")]
    public static class BlueprintsCache_Init_Patch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            try
            {
                Main.Logger.Log("База данных Блюпринтов загружена. Начинаем создание кастомной реплики...");

                var camelliaAnswersList = Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint<Kingmaker.DialogSystem.Blueprints.BlueprintAnswersList>("8d80566622d588440b88a02954833b1c");
                if (camelliaAnswersList == null) return;

                var originalAnswer = camelliaAnswersList.Answers[0].Get() as Kingmaker.DialogSystem.Blueprints.BlueprintAnswer;
                if (originalAnswer == null) return;

                // 1. Клонируем объект
                var cloneMethod = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintAnswer).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var myCustomAnswer = (Kingmaker.DialogSystem.Blueprints.BlueprintAnswer)cloneMethod.Invoke(originalAnswer, null);
                myCustomAnswer.name = "MyCustomCamelliaAnswer_0001";

                // 2. Создаем и записываем текст локализации
                var customTextKey = "my_mod_camellia_final_choice_text";
                var customTextValue = "[Мод] Камелия... Я знаю, кто ты на самом деле. И мне всё равно. Давай уедем вместе.";
                Kingmaker.Localization.LocalizationManager.CurrentPack.PutString(customTextKey, customTextValue);
                
                var locString = new Kingmaker.Localization.LocalizedString();
                typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(locString, customTextKey);
                
                // Записываем текст в найденное нами поле
                var textField = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintAnswer).GetField("Text", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                textField?.SetValue(myCustomAnswer, locString);

                // 3. РЕГИСТРАЦИЯ В БАЗЕ ИГРЫ
                // Генерируем новый уникальный GUID (32 символа) для нашего ответа
                var myGuidString = "fedcba9876543210fedcba9876543210"; 
                var newGuid = Kingmaker.Blueprints.BlueprintGuid.Parse(myGuidString);

                // Записываем GUID в наш объект (поле находится в базовом классе SimpleBlueprint)
                var assetGuidField = typeof(Kingmaker.Blueprints.SimpleBlueprint).GetField("m_AssetGuid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                assetGuidField?.SetValue(myCustomAnswer, newGuid);

                // Официально добавляем наш клон в кэш игры
                Kingmaker.Blueprints.ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(newGuid, myCustomAnswer);

                // 4. СОЗДАНИЕ ПРАВИЛЬНОЙ ССЫЛКИ
                var customReference = new Kingmaker.Blueprints.BlueprintAnswerBaseReference();
                
                // В WotR ссылка ищет объект по GUID через поле deserializedGuid
                var guidField = typeof(Kingmaker.Blueprints.BlueprintReferenceBase).GetField("deserializedGuid", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                
                if (guidField != null)
                {
                    guidField.SetValue(customReference, newGuid);
                    
                    // 5. Добавляем в диалог!
                    camelliaAnswersList.Answers.Add(customReference);
                    Main.Logger.Log("Успех! Уникальная реплика зарегистрирована и добавлена в диалог!");
                }
                else
                {
                    Main.Logger.Log("Критическая ошибка: Поле deserializedGuid не найдено.");
                }
            }
            catch (Exception ex)
            {
                Main.Logger.Log($"Ошибка внутри патча диалога: {ex}");
            }
        }
    }
}