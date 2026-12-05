"""Expected report-view rows derived from data/schema.sql, seed.sql and expanded.sql."""
from collections import Counter
from datetime import date, timedelta
from decimal import Decimal


def expected_rows(fixture):
    if fixture not in {"small", "expanded"}:
        raise ValueError("Неизвестный снимок БД")

    north, south = "Север", "Юг"
    tea, coffee, mug, saucer = "Чай", "Кофе", "Кружка", "Блюдце"
    drink, dish = "Напитки", "Посуда"
    jan5, jan10, jan12, jan13, jan19, jan26 = (date(2026, 1, day) for day in (5, 10, 12, 13, 19, 26))
    feb2 = date(2026, 2, 2)
    rows = {
        "sales": [
            (1, 1, north, tea, drink, jan5, 2, 100, 50, 40),
            (1, 2, north, coffee, drink, jan5, 1, 100, 100, 40),
            (2, 3, south, mug, dish, jan10, 1, 80, 80, None),
            (3, 4, north, tea, drink, jan12, 1, 50, 50, 20),
            (3, 5, north, saucer, dish, jan12, 2, 80, 80, 40),
            (5, 7, south, tea, drink, jan19, 3, 150, 100, 60),
            (6, 8, north, coffee, drink, feb2, 2, 200, 200, 80),
        ],
        "refunds": [
            (1, 1, north, tea, jan5, date(2026, 1, 6), 20),
            (2, 1, north, tea, jan5, jan12, 30),
            (5, 7, south, tea, jan19, date(2026, 2, 3), 50),
        ],
        "orders": [
            (1, north, jan5, "paid"), (2, south, jan10, "paid"),
            (3, north, jan12, "paid"), (4, north, jan13, "cancelled"),
            (5, south, jan19, "paid"), (6, north, feb2, "paid"),
        ],
        "dirty_import": [(1, 15), (1, 15), (2, None), (3, 0), (None, 7)],
        "promotion": [(tea, jan12, jan19)],
        "weekly": [
            (jan5, 280, None, None), (jan12, 130, 280, Decimal("-53.57")),
            (jan19, 150, 130, Decimal("15.38")), (jan26, 0, 150, -100),
        ],
    }
    if fixture == "expanded":
        for index in range(1, 121):
            order_id = 10000 + index
            store = south if index % 2 else north
            day = date(2026, 3, 1) + timedelta(days=index // 24)
            qty = 1 + (index + 1729) % 3
            rows["orders"].append((order_id, store, day, "paid"))
            rows["sales"].append(
                (order_id, order_id, store, tea, drink, day, qty, qty * 50, qty * 50, qty * 20)
            )
    return rows


def verify_snapshot(cursor, fixture):
    for view, rows in expected_rows(fixture).items():
        cursor.execute(f"SELECT * FROM report.{view} LIMIT {len(rows) + 1}")
        if Counter(cursor.fetchall()) != Counter(rows):
            raise RuntimeError(f"Снимок БД не соответствует кейсу: report.{view}")
