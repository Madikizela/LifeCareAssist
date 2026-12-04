using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RuralHealthcare.Web.Pages.Remedies;

public class IndexModel : PageModel
{
    public string? SearchQuery { get; set; }
    public RemedyResult? SelectedRemedy { get; set; }

    public List<ConditionChip> CommonConditions { get; } = new()
    {
        new("🤧", "Common Cold"),
        new("🤒", "Flu / Fever"),
        new("🤢", "Nausea / Vomiting"),
        new("🫁", "Cough"),
        new("🤕", "Headache"),
        new("😮‍💨", "Sore Throat"),
        new("🫀", "High Blood Pressure"),
        new("🩸", "Diarrhoea"),
        new("💊", "Stomach Pain"),
        new("😴", "Insomnia"),
        new("🦷", "Toothache"),
        new("🔴", "Skin Rash"),
        new("🫃", "Constipation"),
        new("😮",  "Acid Reflux"),
        new("🌡️", "Malaria Symptoms"),
        new("💧", "Dehydration"),
        new("🦵", "Muscle Pain"),
        new("👁️", "Eye Infection"),
    };

    public void OnGet() { }

    public IActionResult OnPostSearch(string searchQuery)
    {
        SearchQuery = searchQuery?.Trim() ?? "";
        SelectedRemedy = RemedyKnowledgeBase.Find(SearchQuery);
        return Page();
    }

    public IActionResult OnPostSelectCondition(string condition)
    {
        SearchQuery = condition;
        SelectedRemedy = RemedyKnowledgeBase.Find(condition);
        return Page();
    }
}

public record ConditionChip(string Emoji, string Name);

public class RemedyResult
{
    public string Condition { get; set; } = "";
    public string Explanation { get; set; } = "";
    public List<Remedy> Remedies { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool SafeAtHome { get; set; } = true;
}

public class Remedy
{
    public string Emoji { get; set; } = "";
    public string Name { get; set; } = "";
    public string How { get; set; } = "";
}

public static class RemedyKnowledgeBase
{
    public static RemedyResult Find(string input)
    {
        var lower = input.ToLower();

        foreach (var entry in Entries)
            foreach (var keyword in entry.Keywords)
                if (lower.Contains(keyword))
                    return entry.Result;

        // Generic fallback
        return new RemedyResult
        {
            Condition = input,
            Explanation = "Based on your description, here are some general wellness suggestions. Please consult a healthcare professional for an accurate diagnosis.",
            SafeAtHome = true,
            Remedies = new()
            {
                new() { Emoji = "😴", Name = "Rest & Sleep",        How = "Get at least 8 hours of sleep. Your body heals best at rest." },
                new() { Emoji = "💧", Name = "Hydration",           How = "Drink 8+ glasses of clean water daily. Add a pinch of salt and sugar if feeling weak." },
                new() { Emoji = "🍋", Name = "Warm Lemon & Honey",  How = "Mix juice of half a lemon with a teaspoon of honey in warm water. Drink twice daily." },
                new() { Emoji = "🫚", Name = "Ginger Tea",          How = "Boil fresh ginger slices for 10 minutes. Add honey. Drink 2-3 times a day." },
            },
            Warnings = new()
            {
                "If symptoms last more than 3 days, visit your nearest clinic",
                "Seek immediate help if breathing becomes difficult",
                "Children and elderly should see a doctor sooner",
            }
        };
    }

    private static readonly List<(string[] Keywords, RemedyResult Result)> Entries = new()
    {
        (
            new[] { "cold", "runny nose", "sneezing", "blocked nose", "common cold", "nasal" },
            new RemedyResult
            {
                Condition   = "Common Cold",
                Explanation = "The common cold is a viral infection of the upper respiratory tract. It typically resolves on its own within 7–10 days with proper rest and hydration.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "💨", Name = "Steam Inhalation",     How = "Boil water, add 2 drops of eucalyptus oil or crushed mint leaves. Cover head with towel and inhale for 10 minutes." },
                    new() { Emoji = "🍯", Name = "Honey & Ginger",        How = "Mix 1 tsp fresh grated ginger with 1 tsp honey. Take 3 times daily to soothe the throat and clear congestion." },
                    new() { Emoji = "🍲", Name = "Hot Chicken Broth",     How = "Drink warm broth — it helps clear mucus and keeps you hydrated. Add garlic for extra immune support." },
                    new() { Emoji = "🧂", Name = "Saltwater Nasal Rinse", How = "Mix ¼ tsp salt in 1 cup warm water. Sniff gently into each nostril to flush out mucus." },
                    new() { Emoji = "🧄", Name = "Garlic",                How = "Eat 1–2 raw garlic cloves daily or add to food. Garlic has natural antiviral properties." },
                },
                Warnings = new()
                {
                    "See a doctor if fever exceeds 39°C (102°F)",
                    "Visit a clinic if symptoms worsen after 5 days",
                    "Children under 2 should see a doctor immediately",
                }
            }
        ),
        (
            new[] { "fever", "high temperature", "flu", "influenza", "chills", "body ache", "temperature" },
            new RemedyResult
            {
                Condition   = "Fever / Flu",
                Explanation = "Fever is the body's natural response to infection. Flu causes fever, body aches, fatigue and respiratory symptoms lasting 1–2 weeks.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🛁", Name = "Lukewarm Sponge Bath", How = "Sponge the body with lukewarm (not cold) water to bring down temperature gently. Do not use ice." },
                    new() { Emoji = "🌿", Name = "Willow Bark Tea",      How = "Boil willow bark in water for 20 minutes if available. It contains natural salicylates (aspirin-like). Strain and drink." },
                    new() { Emoji = "🍋", Name = "Ginger & Lemon Tea",   How = "Boil fresh ginger for 10 minutes, add lemon juice and honey. Drink hot 3× daily to sweat out the fever." },
                    new() { Emoji = "💧", Name = "Hydration",             How = "Drink at least 2 litres of water, juice, or soup daily. Fever causes dehydration." },
                    new() { Emoji = "😴", Name = "Rest in Cool Room",     How = "Lie down in a well-ventilated room. Use a light blanket — do not overheat." },
                },
                Warnings = new()
                {
                    "⚠️ Fever above 39.5°C — go to clinic immediately",
                    "⚠️ Any fever in children under 3 months — emergency",
                    "⚠️ Fever with stiff neck or rash — seek emergency care immediately",
                    "Fever lasting more than 3 days needs medical attention",
                }
            }
        ),
        (
            new[] { "cough", "dry cough", "wet cough", "chest cough", "whooping" },
            new RemedyResult
            {
                Condition   = "Cough",
                Explanation = "A cough is the body's way of clearing the airways. Most coughs are caused by viral infections and resolve within 2–3 weeks.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🍯", Name = "Honey & Black Pepper",    How = "Mix 1 tsp honey with a pinch of black pepper. Take 3 times daily. Honey coats the throat and reduces irritation." },
                    new() { Emoji = "🌿", Name = "Thyme Tea",               How = "Steep 2 tsp fresh or dried thyme in boiling water for 10 minutes. Add honey. Drink 3× daily." },
                    new() { Emoji = "💨", Name = "Steam with Eucalyptus",   How = "Inhale steam from hot water with a few drops of eucalyptus oil to loosen mucus." },
                    new() { Emoji = "🍋", Name = "Ginger, Honey & Lemon",   How = "Mix equal parts ginger juice, honey, and lemon juice. Take 1 tbsp every 4 hours." },
                    new() { Emoji = "🧂", Name = "Warm Salt Water Gargle",  How = "Dissolve ½ tsp salt in a cup of warm water. Gargle for 30 seconds, 3–4 times daily." },
                },
                Warnings = new()
                {
                    "Cough with blood — see a doctor immediately",
                    "Cough lasting more than 3 weeks needs investigation for TB",
                    "Difficulty breathing — go to emergency",
                    "Cough with high fever needs clinic visit",
                }
            }
        ),
        (
            new[] { "headache", "head pain", "migraine", "head ache", "temple" },
            new RemedyResult
            {
                Condition   = "Headache / Migraine",
                Explanation = "Headaches can be caused by tension, dehydration, sinus congestion, or eyestrain.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🧊", Name = "Cold/Warm Compress",   How = "For tension headache: apply warm cloth to neck and shoulders. For migraine: apply cold cloth to forehead." },
                    new() { Emoji = "🌿", Name = "Peppermint Oil",        How = "Apply diluted peppermint oil (mixed with coconut oil) to temples and forehead. Gently massage in circular motions." },
                    new() { Emoji = "💧", Name = "Hydration",             How = "Drink 2 large glasses of water immediately — dehydration is the #1 cause of headaches." },
                    new() { Emoji = "🫚", Name = "Ginger Tea",            How = "Boil fresh ginger for 10 minutes. Drink slowly. Ginger reduces inflammation and pain." },
                    new() { Emoji = "😴", Name = "Rest in Dark Room",     How = "Lie down in a quiet, dark room. Close eyes and breathe deeply for 20 minutes." },
                },
                Warnings = new()
                {
                    "⚠️ Sudden severe 'thunderclap' headache — emergency, possible stroke",
                    "Headache with fever and stiff neck — meningitis risk, go immediately",
                    "Headache after head injury needs medical assessment",
                    "Frequent headaches (more than 15 days/month) need investigation",
                }
            }
        ),
        (
            new[] { "sore throat", "throat pain", "tonsils", "swallowing pain", "strep" },
            new RemedyResult
            {
                Condition   = "Sore Throat",
                Explanation = "A sore throat is usually caused by a viral infection and resolves within a week. Bacterial infections (strep throat) may need antibiotics from a clinic.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🧂", Name = "Salt Water Gargle",        How = "Mix 1 tsp salt in a glass of warm water. Gargle for 30 seconds every 2–3 hours." },
                    new() { Emoji = "🍯", Name = "Honey & Warm Water",        How = "Mix 2 tsp honey in warm water with a squeeze of lemon. Sip slowly 4–5 times daily." },
                    new() { Emoji = "🥛", Name = "Turmeric Milk",             How = "Add ½ tsp turmeric to a cup of warm milk. Drink before bed. Turmeric has anti-inflammatory properties." },
                    new() { Emoji = "🌿", Name = "Clove Tea",                 How = "Boil 3–4 cloves in water for 5 minutes. Strain and sip slowly. Cloves are natural analgesics." },
                    new() { Emoji = "🫙", Name = "Apple Cider Vinegar",       How = "Mix 1 tbsp apple cider vinegar in a cup of warm water. Gargle then swallow. Do 2× daily." },
                },
                Warnings = new()
                {
                    "Severe throat swelling making it hard to breathe — emergency",
                    "White patches on tonsils with high fever — likely strep, needs antibiotics",
                    "Sore throat lasting more than 7 days needs clinic visit",
                }
            }
        ),
        (
            new[] { "nausea", "vomiting", "stomach upset", "feel sick", "throwing up", "queasy" },
            new RemedyResult
            {
                Condition   = "Nausea & Vomiting",
                Explanation = "Nausea and vomiting are usually caused by viral gastroenteritis, food poisoning, or motion sickness. The main concern is dehydration.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🫚", Name = "Ginger",          How = "Chew on a small piece of fresh ginger or sip ginger tea. Ginger is one of the most effective natural anti-nausea remedies." },
                    new() { Emoji = "💧", Name = "ORS Solution",     How = "Mix 1 litre clean water + 6 tsp sugar + ½ tsp salt. Sip slowly every few minutes to prevent dehydration." },
                    new() { Emoji = "🌿", Name = "Peppermint Tea",   How = "Steep peppermint leaves in hot water for 5 minutes. Sip slowly to calm the stomach." },
                    new() { Emoji = "🍌", Name = "BRAT Diet",        How = "Once vomiting stops, eat only Bananas, Rice, Applesauce, Toast until stomach settles." },
                    new() { Emoji = "🍋", Name = "Lemon Smell",      How = "Cut a lemon and inhale the scent deeply. Research shows lemon scent reduces nausea significantly." },
                },
                Warnings = new()
                {
                    "⚠️ Blood in vomit — emergency",
                    "Vomiting in children under 1 year — see a doctor",
                    "Unable to keep any fluids down for 24 hours — dehydration risk",
                    "Vomiting with severe abdominal pain — could be appendicitis",
                }
            }
        ),
        (
            new[] { "diarrhoea", "diarrhea", "loose stool", "runny stomach", "watery stool" },
            new RemedyResult
            {
                Condition   = "Diarrhoea",
                Explanation = "Diarrhoea is usually caused by infection, food poisoning, or stress. The biggest danger is dehydration, especially in children and elderly.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "💧", Name = "ORS Solution",         How = "Mix 1 litre clean water + 6 tsp sugar + ½ tsp salt. Drink continuously throughout the day." },
                    new() { Emoji = "🍌", Name = "Banana",               How = "Eat ripe bananas — they are rich in potassium which is lost during diarrhoea, and pectin helps firm stools." },
                    new() { Emoji = "🍚", Name = "Rice Water",           How = "Boil white rice, strain the water and drink it. Rice water helps bind loose stools." },
                    new() { Emoji = "🥛", Name = "Yoghurt / Amasi",      How = "Eat plain yoghurt or amasi — the live cultures (probiotics) restore good gut bacteria." },
                    new() { Emoji = "🍵", Name = "Black Tea",            How = "Drink strong plain black tea (no milk). The tannins help reduce intestinal inflammation." },
                },
                Warnings = new()
                {
                    "⚠️ Blood in stool — see a doctor urgently",
                    "Signs of dehydration (no urination, dry mouth, dizziness) — emergency",
                    "Diarrhoea in infants under 6 months — see doctor same day",
                    "More than 10 loose stools in a day — medical attention needed",
                    "Diarrhoea lasting more than 5 days — clinic visit required",
                }
            }
        ),
        (
            new[] { "stomach pain", "abdominal pain", "stomach cramps", "belly pain", "stomach ache" },
            new RemedyResult
            {
                Condition   = "Stomach Pain / Cramps",
                Explanation = "Stomach pain can be caused by indigestion, gas, constipation, or stress. Most mild stomach pains resolve with simple home remedies.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🫙", Name = "Warm Water Bottle",  How = "Place a warm (not hot) water bottle on the abdomen for 15–20 minutes to relax muscle cramps." },
                    new() { Emoji = "🌿", Name = "Peppermint Tea",     How = "Steep fresh peppermint leaves in hot water for 5 minutes. Sip slowly — peppermint relaxes stomach muscles." },
                    new() { Emoji = "🌱", Name = "Fennel Seeds",       How = "Chew ½ tsp fennel seeds or steep them in hot water for 10 minutes. Excellent for gas and bloating." },
                    new() { Emoji = "🫚", Name = "Ginger Tea",         How = "Boil fresh ginger for 10 minutes. Ginger reduces inflammation and soothes digestive issues." },
                    new() { Emoji = "🚫", Name = "Avoid Trigger Foods", How = "Avoid fried food, spicy food, carbonated drinks and dairy until pain resolves." },
                },
                Warnings = new()
                {
                    "⚠️ Severe pain that does not let you stand straight — emergency",
                    "Pain in lower right abdomen with fever — possible appendicitis",
                    "Pain after injury to abdomen — seek emergency care",
                    "Stomach pain with vomiting blood — emergency",
                }
            }
        ),
        (
            new[] { "high blood pressure", "hypertension", "blood pressure", " bp " },
            new RemedyResult
            {
                Condition   = "High Blood Pressure",
                Explanation = "High blood pressure (hypertension) is very common and serious if untreated. Natural remedies can help manage it but do not replace prescribed medication.",
                SafeAtHome  = false,
                Remedies    = new()
                {
                    new() { Emoji = "🧂", Name = "Reduce Salt Intake",   How = "Limit salt to less than 5g per day. Avoid adding extra salt to food. Check labels on processed foods." },
                    new() { Emoji = "🌺", Name = "Hibiscus Tea (Sorrel)", How = "Brew dried hibiscus flowers in hot water for 15 minutes. Drink 1–2 cups daily. Studies show it reduces blood pressure." },
                    new() { Emoji = "🧄", Name = "Garlic",               How = "Eat 1–2 raw garlic cloves daily or take garlic supplement. Garlic has proven blood pressure lowering effects." },
                    new() { Emoji = "😮‍💨", Name = "Deep Breathing",      How = "Practice slow, deep breathing for 10 minutes twice daily. Breathe in for 4 counts, hold 4, out for 6." },
                    new() { Emoji = "🚶", Name = "Exercise",             How = "30 minutes of brisk walking daily is one of the most effective ways to reduce blood pressure." },
                },
                Warnings = new()
                {
                    "⚠️ BP above 180/120 — hypertensive crisis, go to emergency immediately",
                    "Severe headache + blurred vision + BP very high — stroke risk",
                    "Never stop prescribed blood pressure medication without doctor advice",
                    "Regular clinic monitoring is essential for hypertension",
                }
            }
        ),
        (
            new[] { "insomnia", "cannot sleep", "sleep problem", "sleepless", "awake at night" },
            new RemedyResult
            {
                Condition   = "Insomnia / Sleep Problems",
                Explanation = "Insomnia is difficulty falling or staying asleep. It is often caused by stress, anxiety, poor sleep habits, or too much screen time.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🌼", Name = "Chamomile Tea",           How = "Drink a cup of chamomile tea 30–60 minutes before bed. It has natural sedative properties." },
                    new() { Emoji = "🥛", Name = "Warm Milk with Honey",    How = "Drink warm milk with 1 tsp honey at bedtime. Milk contains tryptophan which promotes sleep." },
                    new() { Emoji = "🌙", Name = "Sleep Routine",           How = "Go to bed at the same time every night. Avoid screens 1 hour before bed. Keep room dark and cool." },
                    new() { Emoji = "💜", Name = "Lavender",                How = "Put a few drops of lavender oil on your pillow or inhale before bed. It reduces anxiety and promotes sleep." },
                    new() { Emoji = "🍌", Name = "Magnesium-rich Foods",    How = "Eat bananas, pumpkin seeds, spinach or nuts before bed. Magnesium deficiency is linked to insomnia." },
                },
                Warnings = new()
                {
                    "Insomnia lasting more than 4 weeks needs professional evaluation",
                    "If caused by anxiety/depression — seek mental health support",
                    "Avoid sleeping pills without doctor prescription",
                }
            }
        ),
        (
            new[] { "toothache", "tooth pain", "dental pain", "tooth ache", "gum pain" },
            new RemedyResult
            {
                Condition   = "Toothache",
                Explanation = "Toothache is usually caused by tooth decay, infection, or a cracked tooth. Home remedies provide temporary relief but the underlying cause needs dental treatment.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🌿", Name = "Clove Oil",                 How = "Apply a small amount of clove oil to the affected tooth using a cotton ball. Cloves contain eugenol, a natural anaesthetic." },
                    new() { Emoji = "🧂", Name = "Salt Water Rinse",          How = "Rinse with warm salt water for 1 minute. Repeat every few hours. Reduces inflammation and kills bacteria." },
                    new() { Emoji = "🧄", Name = "Garlic Paste",              How = "Crush a garlic clove to make a paste, add a pinch of salt. Apply to the painful tooth. Garlic kills oral bacteria." },
                    new() { Emoji = "🧊", Name = "Cold Compress",             How = "Hold an ice pack wrapped in cloth on your cheek for 15–20 minutes to reduce swelling and numb pain." },
                    new() { Emoji = "🫙", Name = "Hydrogen Peroxide Rinse",   How = "Mix equal parts 3% hydrogen peroxide and water. Rinse for 30 seconds (do not swallow). Kills bacteria." },
                },
                Warnings = new()
                {
                    "Tooth pain with fever and facial swelling — dental abscess, see dentist urgently",
                    "Tooth knocked out — keep in milk and see dentist within 1 hour",
                    "All toothaches should be seen by a dentist — home remedies are temporary only",
                }
            }
        ),
        (
            new[] { "skin rash", "rash", "itchy skin", "hives", "eczema", "allergic reaction", "itching" },
            new RemedyResult
            {
                Condition   = "Skin Rash / Itching",
                Explanation = "Skin rashes can be caused by allergies, contact with irritants, insect bites, or infections. Most mild rashes respond well to simple topical treatments.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🌵", Name = "Aloe Vera Gel",    How = "Apply fresh aloe vera gel directly from the plant to the rash. Leave for 30 minutes, rinse. Do 2–3× daily." },
                    new() { Emoji = "🌾", Name = "Oatmeal Bath",     How = "Add 1 cup of ground oats to lukewarm bath water. Soak for 15–20 minutes. Oatmeal soothes irritated skin." },
                    new() { Emoji = "🧊", Name = "Cold Compress",    How = "Apply a cold, damp cloth to the rash for 15 minutes to reduce itching and swelling." },
                    new() { Emoji = "🥥", Name = "Coconut Oil",      How = "Apply virgin coconut oil to the rash. It has antibacterial and anti-inflammatory properties." },
                    new() { Emoji = "🚫", Name = "Avoid Triggers",   How = "Avoid soaps with fragrance, tight clothing, hot showers, and any new products until rash clears." },
                },
                Warnings = new()
                {
                    "⚠️ Rash with breathing difficulty — anaphylaxis, call emergency immediately",
                    "Widespread rash with fever and blisters — seek medical care urgently",
                    "Rash on face or genitals — see a doctor",
                    "Rash not improving after 7 days needs clinic assessment",
                }
            }
        ),
        (
            new[] { "constipation", "cannot poo", "hard stool", "cannot pass stool" },
            new RemedyResult
            {
                Condition   = "Constipation",
                Explanation = "Constipation occurs when bowel movements are infrequent or difficult. It is usually caused by low fibre diet, dehydration, or lack of exercise.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🍋", Name = "Warm Water with Lemon", How = "Drink a large glass of warm water with lemon juice first thing in the morning on an empty stomach." },
                    new() { Emoji = "🥦", Name = "Fibre-rich Foods",      How = "Eat more vegetables, fruits (especially prunes and pawpaw), legumes and whole grains every day." },
                    new() { Emoji = "🫐", Name = "Prune Juice",           How = "Drink half a cup of prune juice in the morning. Prunes are a natural, effective laxative." },
                    new() { Emoji = "🚶", Name = "Exercise",              How = "A 30-minute walk stimulates the bowels and improves digestion significantly." },
                    new() { Emoji = "🫙", Name = "Castor Oil",            How = "Take 1 tsp castor oil in the morning (not on a full stomach). Traditional and effective constipation remedy." },
                },
                Warnings = new()
                {
                    "Constipation with severe abdominal pain — see a doctor",
                    "Blood in stool — seek medical attention urgently",
                    "Constipation alternating with diarrhoea — needs medical investigation",
                    "No bowel movement for more than 7 days — seek medical help",
                }
            }
        ),
        (
            new[] { "acid reflux", "heartburn", "indigestion", "acidity", "burning chest" },
            new RemedyResult
            {
                Condition   = "Acid Reflux / Heartburn",
                Explanation = "Acid reflux occurs when stomach acid flows back into the oesophagus. It causes a burning feeling in the chest and throat.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🥛", Name = "Cold Milk",              How = "Drink a glass of cold milk. The calcium neutralises stomach acid quickly. No added flavouring." },
                    new() { Emoji = "🌿", Name = "Aloe Vera Juice",        How = "Drink ½ cup aloe vera juice before meals. It soothes the oesophagus and reduces inflammation." },
                    new() { Emoji = "🫚", Name = "Ginger Tea",             How = "Sip ginger tea before or after meals. Ginger reduces inflammation and calms digestive acid." },
                    new() { Emoji = "🧂", Name = "Baking Soda in Water",   How = "Mix ½ tsp baking soda in a glass of water. Drink slowly. This quickly neutralises acid. Use sparingly." },
                    new() { Emoji = "🛏️", Name = "Elevate Head While Sleeping", How = "Raise the head of your bed by 15–20cm or use extra pillows. Gravity prevents acid from rising." },
                },
                Warnings = new()
                {
                    "Persistent heartburn more than twice a week needs medical evaluation",
                    "Difficulty swallowing with heartburn — see a doctor",
                    "Chest pain can be mistaken for heartburn — if unsure, seek emergency care",
                    "Long-term untreated acid reflux can damage the oesophagus",
                }
            }
        ),
        (
            new[] { "malaria", "malaria symptoms", "mosquito bite", "chills and fever" },
            new RemedyResult
            {
                Condition   = "Malaria Symptoms",
                Explanation = "Malaria is a serious disease caused by parasites transmitted by mosquitoes. Home remedies may ease symptoms but malaria REQUIRES medical treatment.",
                SafeAtHome  = false,
                Remedies    = new()
                {
                    new() { Emoji = "🌿", Name = "Neem Leaf Tea",         How = "Boil neem leaves in water for 10 minutes. Drink 1 cup 3× daily. Neem has traditional antimalarial properties." },
                    new() { Emoji = "🧄", Name = "Garlic",                How = "Eat raw garlic or take with honey daily. Garlic has antiparasitic properties." },
                    new() { Emoji = "🍋", Name = "Ginger & Lemon Tea",    How = "Boil ginger with lemon juice. Drink hot to manage fever and chills." },
                    new() { Emoji = "💧", Name = "Hydration",             How = "Drink at least 3 litres of water, juice, or broth daily. Malaria fever causes severe dehydration." },
                    new() { Emoji = "😴", Name = "Rest",                  How = "Complete bed rest is essential. The body needs all energy to fight the parasite." },
                },
                Warnings = new()
                {
                    "⚠️ MALARIA IS LIFE-THREATENING — Go to clinic immediately for a blood test and treatment",
                    "Home remedies do not kill the malaria parasite — antimalaria drugs are required",
                    "Confusion, seizures or difficulty breathing with malaria — emergency",
                    "Children with malaria symptoms need urgent medical attention",
                }
            }
        ),
        (
            new[] { "dehydration", "dehydrated", "dry mouth", "no urination", "thirsty" },
            new RemedyResult
            {
                Condition   = "Dehydration",
                Explanation = "Dehydration occurs when the body loses more fluids than it takes in. It is common after diarrhoea, vomiting, excessive sweating, or not drinking enough.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "💧", Name = "ORS Solution",          How = "Mix 1 litre clean water + 6 tsp sugar + ½ tsp salt. Sip constantly — this is the gold standard treatment." },
                    new() { Emoji = "🥥", Name = "Coconut Water",         How = "Drink fresh coconut water — it naturally replenishes electrolytes lost through sweat and diarrhoea." },
                    new() { Emoji = "🍌", Name = "Banana",                How = "Eat a banana to restore potassium lost during dehydration." },
                    new() { Emoji = "🍵", Name = "Warm Broth",            How = "Sip warm vegetable or chicken broth to restore sodium and fluid levels." },
                    new() { Emoji = "🚫", Name = "Avoid Caffeine & Alcohol", How = "Avoid coffee, tea, and alcohol — they increase fluid loss. Stick to water and electrolyte drinks." },
                },
                Warnings = new()
                {
                    "⚠️ No urination for 8+ hours — severe dehydration, seek medical care",
                    "Confusion or dizziness with dehydration — emergency",
                    "Dehydration in infants — see a doctor immediately",
                    "Sunken eyes or very dry skin — moderate to severe dehydration, go to clinic",
                }
            }
        ),
        (
            new[] { "muscle pain", "muscle ache", "sore muscles", "body pain", "joint pain", "aching" },
            new RemedyResult
            {
                Condition   = "Muscle Pain / Body Aches",
                Explanation = "Muscle pain is usually caused by overexertion, tension, or illness. Most muscle aches resolve within 3–5 days with rest and home treatment.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🛁", Name = "Epsom Salt Bath",       How = "Add 2 cups of Epsom salt (magnesium sulphate) to a warm bath. Soak for 20 minutes. Relaxes muscle tension." },
                    new() { Emoji = "🌿", Name = "Arnica Gel",            How = "Apply arnica gel or cream to sore muscles. It is a natural anti-inflammatory." },
                    new() { Emoji = "🔥", Name = "Heat Therapy",          How = "Apply a warm compress or hot water bottle to sore muscles for 15–20 minutes. Heat increases blood flow." },
                    new() { Emoji = "🧊", Name = "Ice Pack (first 24h)",   How = "For the first 24 hours after strain, apply ice for 15 minutes to reduce swelling." },
                    new() { Emoji = "🫚", Name = "Ginger & Turmeric Tea", How = "Boil ginger and turmeric together. Drink twice daily. Both have powerful anti-inflammatory properties." },
                },
                Warnings = new()
                {
                    "Muscle pain with severe swelling or bruising — possible fracture, see a doctor",
                    "Pain that gets worse with rest — could be an inflammatory condition",
                    "Chest muscle pain — could be cardiac, seek emergency care",
                    "Muscle pain with fever for more than 3 days — needs clinic visit",
                }
            }
        ),
        (
            new[] { "eye infection", "eye pain", "red eye", "conjunctivitis", "pink eye", "discharge from eye" },
            new RemedyResult
            {
                Condition   = "Eye Infection (Conjunctivitis)",
                Explanation = "Pink eye or conjunctivitis is an inflammation of the eye usually caused by virus, bacteria, or allergy. It is highly contagious.",
                SafeAtHome  = true,
                Remedies    = new()
                {
                    new() { Emoji = "🧂", Name = "Saline Eye Rinse",      How = "Mix ½ tsp salt in 1 cup cooled boiled water. Use a clean dropper to rinse each eye 2–3× daily." },
                    new() { Emoji = "🍵", Name = "Warm Green Tea Bags",   How = "Steep green tea bags, let cool. Place over closed eyelids for 10 minutes. The tannins reduce inflammation." },
                    new() { Emoji = "🧊", Name = "Cold Compress",         How = "For allergic conjunctivitis: apply a cold, damp cloth over closed eyes for 10 minutes to reduce itching." },
                    new() { Emoji = "🤲", Name = "Strict Hand Hygiene",   How = "Wash hands thoroughly before and after touching eyes. Do not share towels or pillowcases." },
                    new() { Emoji = "🧹", Name = "Clean Pillowcases Daily", How = "Change pillowcases every day while infected to prevent re-infection." },
                },
                Warnings = new()
                {
                    "Eye pain with vision changes — see a doctor urgently",
                    "Eye infection not improving after 3 days — may need antibiotic drops",
                    "Eye injuries — do not rub, see a doctor immediately",
                    "Newborns with eye discharge — urgent medical care required",
                }
            }
        ),
    };
}
