using System;
using System.Reflection;
using System.Collections.Generic;
using UnityModManagerNet;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.Localization;
using Kingmaker.ElementsSystem;

namespace MyFirstPathfinderMod
{
    public static class Main
    {
        public static UnityModManager.ModEntry.ModLogger Logger;
        public static bool Enabled;
        private static Harmony m_Harmony;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Logger = modEntry.Logger;
            m_Harmony = new Harmony(modEntry.Info.Id);
            modEntry.OnToggle = OnToggle;

            Logger.Log("Мод MyFirstPathfinderMod (Курс 2: Анатомия) загружен.");
            return true;
        }

        public static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (Enabled == value) return true;
            Enabled = value;

            if (Enabled)
            {
                Logger.Log("Активация патчей...");
                try
                {
                    m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
                }
                catch (Exception ex)
                {
                    Logger.Log($"Ошибка применения патчей: {ex}");
                }
            }
            else
            {
                Logger.Log("Деактивация патчей...");
                m_Harmony.UnpatchAll(modEntry.Info.Id);
            }

            return true;
        }
    }

    // =========================================================================
    // ИНСТРУМЕНТ КУРСА 2: АНАЛИЗАТОР АНАТОМИИ ИГРЫ
    // =========================================================================
    public static class BlueprintAnalyzer
    {
        public static void DumpCueStructure(string guid)
        {
            var cue = ResourcesLibrary.TryGetBlueprint<BlueprintCue>(guid);
            if (cue == null)
            {
                Main.Logger.Log($"[Analyzer] Блюпринт с GUID {guid} не найден в кэше игры.");
                return;
            }

            Main.Logger.Log("------------------------------------------------------------");
            Main.Logger.Log($"[Analyzer] Сканирование структуры BlueprintCue: {cue.name}");
            Main.Logger.Log($"[Analyzer] GUID: {cue.AssetGuid}");
            Main.Logger.Log($"[Analyzer] Текст реплики: \"{cue.Text?.ToString()}\"");
            
            if (cue.Conditions?.Conditions != null)
            {
                Main.Logger.Log($"[Analyzer] Найдено условий (Conditions): {cue.Conditions.Conditions.Length}");
                foreach (var cond in cue.Conditions.Conditions)
                {
                    if (cond == null) continue;
                    Main.Logger.Log($"  -> Тип условия: {cond.GetType().Name} | Включено: {cond.Not}");
                    
                    // Если это проверка этюда, заглянем глубже через декомпиляцию полей
                    if (cond.GetType().Name == "EtudeStatus")
                    {
                        var etudeField = cond.GetType().GetField("m_Etude", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var etudeRef = etudeField?.GetValue(cond);
                        Main.Logger.Log($"     [EtudeStatus] Ссылка на Этюд (m_Etude): {etudeRef?.ToString()}");
                    }
                }
            }
            else
            {
                Main.Logger.Log("[Analyzer] Условия отсутствуют (Доступно всем).");
            }
            Main.Logger.Log("------------------------------------------------------------");
        }
    }

    // =========================================================================
    // РЕФАКТОРИНГ: РАСШИРЕНИЯ ДЛЯ БЕЗОПАСНОЙ РАБОТЫ С РЕФЛЕКСИЕЙ (ОНТОЛОГИЯ ДАННЫХ)
    // =========================================================================
    public static class BlueprintReflectionExtensions
    {
        public static T CloneBlueprint<T>(this T original) where T : SimpleBlueprint
        {
            var cloneMethod = typeof(T).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
            return (T)cloneMethod?.Invoke(original, null);
        }

        public static void SetPrivateField(this object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null) // Ищем в базовых классах, если не нашли в дочернем
                field = obj.GetType().BaseEntity()?.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            
            field?.SetValue(obj, value);
        }

        private static Type BaseEntity(this Type type)
        {
            if (type == null) return null;
            if (type.BaseType?.Name == "SimpleBlueprint" || type.BaseType?.Name == "BlueprintReferenceBase") return type.BaseType;
            return type.BaseType?.BaseEntity();
        }
    }

    // =========================================================================
    // ТОЧКА ВХОДА МОДИФИКАЦИИ
    // =========================================================================
    [HarmonyPatch(typeof(BlueprintsCache), "Init")]
    public static class BlueprintsCache_Init_Patch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            try
            {
                // УРОК КУРСА 2: Перед тем как что-то менять, изучаем анатомию оригинала прямо в рантайме!
                // Сканируем официальную реплику Демона (Cue_0054), чтобы проверить её внутренности
                BlueprintAnalyzer.DumpCueStructure("68507d699b3ebf2479b94a5a41fae4ef");

                Main.Logger.Log("Запуск сборки кастомной развилки диалога...");

                // --- 1. СБОР ИСХОДНЫХ ДАННЫХ ---
                var camelliaAnswersList = ResourcesLibrary.TryGetBlueprint<BlueprintAnswersList>("8d80566622d588440b88a02954833b1c");
                var originalAnswer = camelliaAnswersList?.Answers[0].Get() as BlueprintAnswer;
                var originalCue = ResourcesLibrary.TryGetBlueprint<BlueprintCue>("315c346a989b97441a70ab4d4e633964");

                if (originalAnswer == null || originalCue == null) return;

                // --- 2. СОЗДАНИЕ ОТВЕТА ИГРОКА ---
                var myCustomAnswer = originalAnswer.CloneBlueprint();
                myCustomAnswer.name = "MyCustomCamelliaAnswer_0001";
                
                LocalizationManager.CurrentPack.PutString("my_mod_camellia_answer", "[Мод] Камелия... Пусть я и знаю, какая ты на самом деле, мне всё равно. Может, уедем вместе, когда всё закончится?.");
                var answerLoc = new LocalizedString();
                answerLoc.SetPrivateField("m_Key", "my_mod_camellia_answer");
                myCustomAnswer.SetPrivateField("Text", answerLoc);

                var myAnswerGuid = BlueprintGuid.Parse("fedcba9876543210fedcba9876543210");
                myCustomAnswer.SetPrivateField("m_AssetGuid", myAnswerGuid);
                ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(myAnswerGuid, myCustomAnswer);
                
                // --- 3. СОЗДАНИЕ РЕПЛИКИ ДЕМОНА ---
                var demonCue = originalCue.CloneBlueprint();
                demonCue.name = "MyCustomCamelliaCue_Demon";
                
                LocalizationManager.CurrentPack.PutString("my_mod_camellia_demon_cue", "О, мой рогатый господин... Какая нелепая трата времени на побеги. Зачем уезжать, когда мы можем разорвать этот мир на куски прямо здесь? Выпотрошить их всех, упиваясь криками, а потом... заняться друг другом на их горячих, окровавленных останках. Но если ты настаиваешь на Рубеже — я пойду за тобой. Соберем там лучшую жатву.");
                var demonCueLoc = new LocalizedString();
                demonCueLoc.SetPrivateField("m_Key", "my_mod_camellia_demon_cue");
                demonCue.SetPrivateField("Text", demonCueLoc);

                // Извлечение Этюда Демона из оригинального Cue_0054
                Condition demonEtudeCondition = null;
                var officialDemonCue = ResourcesLibrary.TryGetBlueprint<BlueprintCue>("68507d699b3ebf2479b94a5a41fae4ef");
                
                if (officialDemonCue?.Conditions?.Conditions != null)
                {
                    foreach (var cond in officialDemonCue.Conditions.Conditions)
                    {
                        if (cond?.GetType().Name == "EtudeStatus")
                        {
                            var cloneMethod = cond.GetType().GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
                            demonEtudeCondition = cloneMethod?.Invoke(cond, null) as Condition;
                            break;
                        }
                    }
                }

                var demonConditionsChecker = new ConditionsChecker { Operation = Operation.And };
                if (demonEtudeCondition != null)
                {
                    demonConditionsChecker.Conditions = new[] { demonEtudeCondition };
                    Main.Logger.Log("Успешно импортирована проверка EtudeStatus для Демона.");
                }
                else
                {
                    demonConditionsChecker.Conditions = new Condition[0];
                }
                demonCue.Conditions = demonConditionsChecker;

                var demonCueGuid = BlueprintGuid.Parse("aaaabbbbccccddddeeeeffff00001111");
                demonCue.SetPrivateField("m_AssetGuid", demonCueGuid);
                ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(demonCueGuid, demonCue);

                // --- 4. СОЗДАНИЕ ДЕФОЛТНОЙ РЕПЛИКИ ---
                var defaultCue = originalCue.CloneBlueprint();
                defaultCue.name = "MyCustomCamelliaCue_Default";
                
                LocalizationManager.CurrentPack.PutString("my_mod_camellia_default_cue", "Уехать?.. С тобой? Если обещаешь, что не будет скучно, после похода в Рубеж.");
                var defaultCueLoc = new LocalizedString();
                defaultCueLoc.SetPrivateField("m_Key", "my_mod_camellia_default_cue");
                defaultCue.SetPrivateField("Text", defaultCueLoc);
                defaultCue.Conditions = new ConditionsChecker { Conditions = new Condition[0] };

                var defaultCueGuid = BlueprintGuid.Parse("11110000ffffeeeeddddccccbbbbaaaa");
                defaultCue.SetPrivateField("m_AssetGuid", defaultCueGuid);
                ResourcesLibrary.BlueprintsCache.AddCachedBlueprint(defaultCueGuid, defaultCue);

                // --- 5. СВЯЗЫВАНИЕ И ИНЪЕКЦИЯ ---
                var demonCueRef = new BlueprintCueBaseReference();
                demonCueRef.SetPrivateField("deserializedGuid", demonCueGuid);

                var defaultCueRef = new BlueprintCueBaseReference();
                defaultCueRef.SetPrivateField("deserializedGuid", defaultCueGuid);

                var newCueSelection = new Kingmaker.DialogSystem.CueSelection
                {
                    Cues = new List<BlueprintCueBaseReference> { demonCueRef, defaultCueRef }
                };
                myCustomAnswer.NextCue = newCueSelection;

                var myAnswerRef = new BlueprintAnswerBaseReference();
                myAnswerRef.SetPrivateField("deserializedGuid", myAnswerGuid);
                camelliaAnswersList.Answers.Add(myAnswerRef);

                Main.Logger.Log("Модификация успешно интегрирована в BlueprintCatalog.");
            }
            catch (Exception ex)
            {
                Main.Logger.Log($"Критическая ошибка патча: {ex}");
            }
        }
    }
}