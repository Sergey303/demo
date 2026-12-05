"""Deterministic token overlap, no embedding or network dependency."""
import re

TOKEN = re.compile(r"[а-яёa-z]+", re.IGNORECASE)
CUES = {
    "gross_sales": "выручка валовая валовую продажи сумма",
    "net_sales": "чистая чистую выручка возвраты когорта",
    "average_check": "средний чек чека заказов",
    "gross_margin": "маржа марже себестоимость себестоимости",
    "refunds": "возврат возвраты возвратов подтверждённых",
    "weekly_growth": "неделя недели неделю рост изменения изменение процент",
}


def tokens(text):
    return {word[:5] for word in TOKEN.findall(text.casefold()) if len(word) >= 3}


def retrieve(question, metrics, limit=3):
    terms = tokens(question)
    ranked = sorted(metrics, key=lambda metric: (
        -len(terms & tokens(CUES[metric["id"]] + " " + metric["definition"])), metric["id"]
    ))
    return ranked[:limit]
