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
                Main.Logger.Log("Начинаем создание цикличной развилки диалога с проверкой Этюдов...");

                // --- 1. ДОСТАЕМ ОРИГИНАЛЫ ---
                var camelliaAnswersList = Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint<Kingmaker.DialogSystem.Blueprints.BlueprintAnswersList>("8d80566622d588440b88a02954833b1c");
                var originalAnswer = camelliaAnswersList?.Answers[0].Get() as Kingmaker.DialogSystem.Blueprints.BlueprintAnswer;
                
                // Берем оригинальный ответ Камелии (Cue_0010) как основу для клонирования реплик
                var originalCue = Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint<Kingmaker.DialogSystem.Blueprints.BlueprintCue>("315c346a989b97441a70ab4d4e633964");
                
                if (originalAnswer == null || originalCue == null) return;

                // Подготавливаем инструменты рефлексии
                var cloneAnswerMethod = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintAnswer).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var cloneCueMethod = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintCue).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var assetGuidField = typeof(Kingmaker.Blueprints.SimpleBlueprint).GetField("m_AssetGuid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var guidFieldRef = typeof(Kingmaker.Blueprints.BlueprintReferenceBase).GetField("deserializedGuid", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                var textFieldAnswer = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintAnswer).GetField("Text", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                var textFieldCue = typeof(Kingmaker.DialogSystem.Blueprints.BlueprintCue).GetField("Text", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

                // --- 2. СОЗДАЕМ НАШ ОТВЕТ ИГРОКА ---
                var myCustomAnswer = (Kingmaker.DialogSystem.Blueprints.BlueprintAnswer)cloneAnswerMethod.Invoke(originalAnswer, null);
                myCustomAnswer.name = "MyCustomCamelliaAnswer_0001";
                
                Kingmaker.Localization.LocalizationManager.CurrentPack.PutString("my_mod_camellia_answer", "[Мод] Камелия... Я знаю, кто ты на самом деле. И мне всё равно. Давай уедем вместе.");
                var answerLoc = new Kingmaker.Localization.LocalizedString();
                typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(answerLoc, "my_mod_camellia_answer");
                textFieldAnswer?.SetValue(myCustomAnswer, answerLoc);

                var myAnswerGuid = Kingmaker.Blueprints.BlueprintGuid.Parse("fedcba9876543210fedcba9876543210");
                assetGuidField?.SetValue(myCustomAnswer, myAnswerGuid);
                Kingmaker.Blueprints.ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(myAnswerGuid, myCustomAnswer);

                // --- 3. СОЗДАЕМ РЕПЛИКУ ДЕМОНА (Чернуха) ---
                var demonCue = (Kingmaker.DialogSystem.Blueprints.BlueprintCue)cloneCueMethod.Invoke(originalCue, null);
                demonCue.name = "MyCustomCamelliaCue_Demon";
                
                Kingmaker.Localization.LocalizationManager.CurrentPack.PutString("my_mod_camellia_demon_cue", "О, мой рогатый господин... Какая нелепая трата времени на побеги. Зачем уезжать, когда мы можем разорвать этот мир на куски прямо здесь? Выпотрошить их всех, упиваясь криками, а потом... заняться друг другом на их горячих, окровавленных останках. Но если ты настаиваешь на Рубеже — я пойду за тобой. Соберем там лучшую жатву.");
                var demonCueLoc = new Kingmaker.Localization.LocalizedString();
                typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(demonCueLoc, "my_mod_camellia_demon_cue");
                textFieldCue?.SetValue(demonCue, demonCueLoc);

                // ХАК: Извлекаем готовую и рабочую проверку Демона из оригинального игрового Cue_0054
                Kingmaker.ElementsSystem.Condition demonEtudeCondition = null;
                var officialDemonCue = Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint<Kingmaker.DialogSystem.Blueprints.BlueprintCue>("68507d699b3ebf2479b94a5a41fae4ef");
                
                if (officialDemonCue != null && officialDemonCue.Conditions?.Conditions != null)
                {
                    foreach (var cond in officialDemonCue.Conditions.Conditions)
                    {
                        if (cond != null && cond.GetType().Name == "EtudeStatus")
                        {
                            // Клонируем официальное условие, чтобы случайно не испортить оригинал в базе игры
                            var cloneConditionMethod = cond.GetType().GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                            demonEtudeCondition = cloneConditionMethod?.Invoke(cond, null) as Kingmaker.ElementsSystem.Condition;
                            break;
                        }
                    }
                }

                var demonConditionsChecker = new Kingmaker.ElementsSystem.ConditionsChecker();
                demonConditionsChecker.Operation = Kingmaker.ElementsSystem.Operation.And;
                
                if (demonEtudeCondition != null)
                {
                    demonConditionsChecker.Conditions = new Kingmaker.ElementsSystem.Condition[] { demonEtudeCondition };
                    Main.Logger.Log("Успешно скопировано официальное условие проверки Этюда Демона!");
                }
                else
                {
                    Main.Logger.Log("Внимание: Не удалось извлечь EtudeStatus из Cue_0054. Ветка Демона останется без проверки!");
                    demonConditionsChecker.Conditions = new Kingmaker.ElementsSystem.Condition[0];
                }
                
                demonCue.Conditions = demonConditionsChecker;

                var demonCueGuid = Kingmaker.Blueprints.BlueprintGuid.Parse("aaaabbbbccccddddeeeeffff00001111");
                assetGuidField?.SetValue(demonCue, demonCueGuid);
                Kingmaker.Blueprints.ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(demonCueGuid, demonCue);

                // --- 4. СОЗДАЕМ СТАНДАРТНУЮ РЕПЛИКУ КАМЕЛИИ ---
                var defaultCue = (Kingmaker.DialogSystem.Blueprints.BlueprintCue)cloneCueMethod.Invoke(originalCue, null);
                defaultCue.name = "MyCustomCamelliaCue_Default";
                
                Kingmaker.Localization.LocalizationManager.CurrentPack.PutString("my_mod_camellia_default_cue", "Уехать?.. С тобой? Если обещаешь, что не будет скучно, после похода в Рубеж.");
                var defaultCueLoc = new Kingmaker.Localization.LocalizedString();
                typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(defaultCueLoc, "my_mod_camellia_default_cue");
                textFieldCue?.SetValue(defaultCue, defaultCueLoc);
                
                defaultCue.Conditions = new Kingmaker.ElementsSystem.ConditionsChecker() { Conditions = new Kingmaker.ElementsSystem.Condition[0] };

                var defaultCueGuid = Kingmaker.Blueprints.BlueprintGuid.Parse("11110000ffffeeeeddddccccbbbbaaaa");
                assetGuidField?.SetValue(defaultCue, defaultCueGuid);
                Kingmaker.Blueprints.ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(defaultCueGuid, defaultCue);

                // --- 5. СВЯЗЫВАЕМ НАШ ОТВЕТ С РЕПЛИКАМИ ---
                var demonCueRef = new Kingmaker.Blueprints.BlueprintCueBaseReference();
                guidFieldRef?.SetValue(demonCueRef, demonCueGuid);

                var defaultCueRef = new Kingmaker.Blueprints.BlueprintCueBaseReference();
                guidFieldRef?.SetValue(defaultCueRef, defaultCueGuid);

                var newCueSelection = new Kingmaker.DialogSystem.CueSelection();
                newCueSelection.Cues = new System.Collections.Generic.List<Kingmaker.Blueprints.BlueprintCueBaseReference>();
                
                newCueSelection.Cues.Add(demonCueRef); 
                newCueSelection.Cues.Add(defaultCueRef);

                myCustomAnswer.NextCue = newCueSelection;

                // --- 6. ВСТАВЛЯЕМ НАШ ОТВЕТ В ДИАЛОГ ---
                var myAnswerRef = new Kingmaker.Blueprints.BlueprintAnswerBaseReference();
                guidFieldRef?.SetValue(myAnswerRef, myAnswerGuid);
                camelliaAnswersList.Answers.Add(myAnswerRef);

                Main.Logger.Log("Успех! Патч полностью собран и готов к работе.");
            }
            catch (Exception ex)
            {
                Main.Logger.Log($"Ошибка внутри патча развилки: {ex}");
            }
        }
    }
}