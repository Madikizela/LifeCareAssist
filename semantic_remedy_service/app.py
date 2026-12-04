"""
Semantic Remedy Matching Service
Uses all-MiniLM-L6-v2 to match symptom descriptions to conditions.
Falls back gracefully if model fails to load.
"""

import json
import logging
from flask import Flask, request, jsonify
from flask_cors import CORS

logging.basicConfig(level=logging.INFO)
log = logging.getLogger(__name__)

app = Flask(__name__)
CORS(app)

# ── Condition embeddings are pre-computed at startup ─────────────────────────
model = None
condition_embeddings = None

CONDITIONS = [
    {
        "id": "common_cold",
        "labels": [
            "common cold runny nose sneezing blocked nose nasal congestion",
            "I have a runny nose and I keep sneezing",
            "blocked nose mucus cold",
        ]
    },
    {
        "id": "flu_fever",
        "labels": [
            "flu fever influenza high temperature chills body aches",
            "I have a fever and body aches feel weak tired",
            "high temperature shivering sweating sick",
        ]
    },
    {
        "id": "cough",
        "labels": [
            "cough dry cough wet cough chest cough persistent cough",
            "I cannot stop coughing have a bad cough",
            "coughing up mucus phlegm chest cough",
        ]
    },
    {
        "id": "headache",
        "labels": [
            "headache migraine head pain temple pressure head",
            "I have a terrible headache pain in my head",
            "head is pounding throbbing headache",
        ]
    },
    {
        "id": "sore_throat",
        "labels": [
            "sore throat throat pain tonsils difficulty swallowing strep",
            "my throat hurts it is painful to swallow",
            "burning throat itchy throat inflamed tonsils",
        ]
    },
    {
        "id": "nausea",
        "labels": [
            "nausea vomiting stomach upset feeling sick throwing up queasy",
            "I feel like vomiting nauseous want to throw up",
            "upset stomach keep vomiting nauseated",
        ]
    },
    {
        "id": "diarrhoea",
        "labels": [
            "diarrhoea diarrhea loose stool runny stomach watery stool",
            "I have runny stomach cannot stop going to toilet",
            "watery loose diarrhoea stomach running stomach",
        ]
    },
    {
        "id": "stomach_pain",
        "labels": [
            "stomach pain abdominal pain stomach cramps belly pain ache",
            "my stomach is cramping hurting abdominal pain",
            "stomach ache cramps bloating gas pain in belly",
        ]
    },
    {
        "id": "high_blood_pressure",
        "labels": [
            "high blood pressure hypertension elevated blood pressure",
            "my blood pressure is high hypertension",
            "blood pressure headache dizziness hypertension",
        ]
    },
    {
        "id": "insomnia",
        "labels": [
            "insomnia cannot sleep sleep problem sleepless awake at night",
            "I cannot fall asleep keep waking up at night",
            "trouble sleeping insomnia restless at night",
        ]
    },
    {
        "id": "toothache",
        "labels": [
            "toothache tooth pain dental pain gum pain aching tooth",
            "I have tooth pain my tooth is hurting badly",
            "throbbing toothache sore gum dental pain",
        ]
    },
    {
        "id": "skin_rash",
        "labels": [
            "skin rash itchy skin hives eczema allergic reaction itching redness",
            "I have a rash my skin is itchy red and inflamed",
            "skin irritation hives allergic rash dermatitis",
        ]
    },
    {
        "id": "constipation",
        "labels": [
            "constipation cannot poo hard stool cannot pass stool",
            "I have not been to the toilet for days constipated",
            "hard stools straining constipated blocked",
        ]
    },
    {
        "id": "acid_reflux",
        "labels": [
            "acid reflux heartburn indigestion acidity burning chest stomach acid",
            "I have heartburn burning in my chest after eating",
            "acid coming up throat burning sensation indigestion",
        ]
    },
    {
        "id": "dehydration",
        "labels": [
            "dehydration thirsty dry mouth dizziness no urine very thirsty",
            "I am very dehydrated not drinking enough water dizzy",
            "dry mouth weakness dehydrated not urinating",
        ]
    },
    {
        "id": "malaria",
        "labels": [
            "malaria shivering shaking chills fever sweating malaria symptoms",
            "I think I have malaria fever coming and going",
            "recurring fever chills sweats body aches malaria",
        ]
    },
    {
        "id": "muscle_pain",
        "labels": [
            "muscle pain body pain muscle ache sore muscles joint pain backache",
            "my muscles are sore and achy whole body hurts",
            "stiff muscles back pain joint aches sore body",
        ]
    },
    {
        "id": "eye_infection",
        "labels": [
            "eye infection pink eye conjunctivitis red eye discharge sore eye",
            "my eye is red and has discharge itchy eyes",
            "conjunctivitis pink eye weeping eye infected eye",
        ]
    },
]


def load_model():
    """Load the model and pre-compute condition embeddings."""
    global model, condition_embeddings
    try:
        from sentence_transformers import SentenceTransformer
        import numpy as np

        log.info("Loading all-MiniLM-L6-v2 model...")
        model = SentenceTransformer("all-MiniLM-L6-v2")

        # Pre-compute embeddings for all condition labels
        log.info("Computing condition embeddings...")
        embeddings = {}
        for condition in CONDITIONS:
            # Encode all label texts for this condition
            label_embeddings = model.encode(
                condition["labels"], convert_to_numpy=True
            )
            # Average them to get a single representative vector
            embeddings[condition["id"]] = np.mean(label_embeddings, axis=0)

        condition_embeddings = embeddings
        log.info(f"Model ready — {len(embeddings)} conditions indexed.")
        return True
    except Exception as e:
        log.error(f"Model load failed: {e}")
        return False


def keyword_fallback(text: str) -> str:
    """Simple keyword matching as fallback."""
    text = text.lower()
    keyword_map = {
        "common_cold": ["cold", "runny", "sneezing", "blocked nose"],
        "flu_fever": ["fever", "flu", "temperature", "chills", "body ache"],
        "cough": ["cough", "coughing"],
        "headache": ["headache", "head pain", "migraine"],
        "sore_throat": ["sore throat", "throat", "tonsils", "swallow"],
        "nausea": ["nausea", "vomit", "sick", "throwing up", "queasy"],
        "diarrhoea": ["diarrhoea", "diarrhea", "runny stomach", "loose stool"],
        "stomach_pain": ["stomach pain", "stomach ache", "cramp", "belly"],
        "high_blood_pressure": ["blood pressure", "hypertension"],
        "insomnia": ["insomnia", "sleep", "awake", "sleepless"],
        "toothache": ["toothache", "tooth pain", "dental", "gum"],
        "skin_rash": ["rash", "itchy", "hives", "eczema", "skin"],
        "constipation": ["constipation", "constipated", "cannot poo", "hard stool"],
        "acid_reflux": ["heartburn", "acid reflux", "indigestion", "acidity"],
        "dehydration": ["dehydration", "thirsty", "dehydrated", "dry mouth"],
        "malaria": ["malaria", "shivering", "shaking chills"],
        "muscle_pain": ["muscle pain", "body pain", "sore muscles", "backache", "joint"],
        "eye_infection": ["eye", "pink eye", "conjunctivitis", "discharge"],
    }
    for condition_id, keywords in keyword_map.items():
        if any(kw in text for kw in keywords):
            return condition_id
    return "unknown"


# ── Routes ────────────────────────────────────────────────────────────────────

@app.route("/health", methods=["GET"])
def health():
    return jsonify({
        "status": "ok",
        "model_loaded": model is not None,
        "conditions_indexed": len(condition_embeddings) if condition_embeddings else 0
    })


@app.route("/match", methods=["POST"])
def match_symptoms():
    """
    Match symptom description to best condition using semantic similarity.
    Body: { "symptoms": "I have a sore throat and fever" }
    Returns: { "condition_id": "flu_fever", "confidence": 0.87, "method": "semantic" }
    """
    try:
        data = request.get_json()
        symptoms = (data or {}).get("symptoms", "").strip()

        if not symptoms:
            return jsonify({"error": "symptoms field required"}), 400

        # Try semantic matching first
        if model is not None and condition_embeddings:
            import numpy as np
            from sklearn.metrics.pairwise import cosine_similarity

            query_embedding = model.encode([symptoms], convert_to_numpy=True)
            
            best_id = None
            best_score = -1.0

            for condition_id, cond_embedding in condition_embeddings.items():
                score = float(cosine_similarity(
                    query_embedding,
                    cond_embedding.reshape(1, -1)
                )[0][0])
                if score > best_score:
                    best_score = score
                    best_id = condition_id

            # If confidence too low, return unknown
            if best_score < 0.25:
                return jsonify({
                    "condition_id": "unknown",
                    "confidence": round(best_score, 3),
                    "method": "semantic"
                })

            return jsonify({
                "condition_id": best_id,
                "confidence": round(best_score, 3),
                "method": "semantic"
            })

        # Fallback to keyword matching
        condition_id = keyword_fallback(symptoms)
        return jsonify({
            "condition_id": condition_id,
            "confidence": 0.7,
            "method": "keyword_fallback"
        })

    except Exception as e:
        log.error(f"Match error: {e}")
        return jsonify({"error": str(e)}), 500


@app.route("/batch_match", methods=["POST"])
def batch_match():
    """Match multiple symptom queries at once."""
    try:
        data = request.get_json()
        queries = (data or {}).get("queries", [])
        results = []
        for q in queries:
            resp = match_single(q)
            results.append(resp)
        return jsonify({"results": results})
    except Exception as e:
        return jsonify({"error": str(e)}), 500


def match_single(symptoms: str) -> dict:
    if model is not None and condition_embeddings:
        import numpy as np
        from sklearn.metrics.pairwise import cosine_similarity
        q = model.encode([symptoms], convert_to_numpy=True)
        best_id, best_score = "unknown", -1.0
        for cid, emb in condition_embeddings.items():
            s = float(cosine_similarity(q, emb.reshape(1, -1))[0][0])
            if s > best_score:
                best_score, best_id = s, cid
        return {"condition_id": best_id if best_score >= 0.25 else "unknown",
                "confidence": round(best_score, 3), "method": "semantic"}
    return {"condition_id": keyword_fallback(symptoms),
            "confidence": 0.7, "method": "keyword_fallback"}


if __name__ == "__main__":
    load_model()
    log.info("Starting Semantic Remedy Service on port 5001...")
    app.run(host="0.0.0.0", port=5001, debug=False)
