"""Independent arithmetic from the fixture specification, with no SQL or agent imports."""
from datetime import datetime
from decimal import Decimal, ROUND_HALF_UP
import unittest
from zoneinfo import ZoneInfo

from evaluation.corpus import load


class Gold(unittest.TestCase):
    def test_independent_arithmetic(self):
        # Transcribed at order-line grain: order, store, day, product, qty, price, cost, refunds.
        lines = [
            (1, "Север", 5, "Чай", 2, 50, 30, (20, 30)),
            (1, "Север", 5, "Кофе", 1, 100, 60, ()),
            (2, "Юг", 10, "Кружка", 1, 80, None, ()),
            (3, "Север", 12, "Чай", 1, 50, 30, ()),
            (3, "Север", 12, "Блюдце", 2, 40, 20, ()),
            (5, "Юг", 19, "Чай", 3, 50, 30, (50,)),
        ]
        rows = {case["id"]: case["rows"] for case in load("evaluation/cases.json")}
        gross = lambda selected: sum(line[4] * line[5] for line in selected)
        net = lambda selected: gross(selected) - sum(sum(line[7]) for line in selected)
        drinks = [line for line in lines if line[3] in {"Чай", "Кофе"}]
        first = [line for line in lines if line[2] < 12]
        first_north = [line for line in first if line[1] == "Север"]
        weeks = [gross(line for line in lines if start <= line[2] < start + 7)
                 for start in (5, 12, 19, 26)]
        growth = [None] + [str((Decimal(now - prev) * 100 / prev)
                              .quantize(Decimal(".01"), rounding=ROUND_HALF_UP))
                           for prev, now in zip(weeks, weeks[1:])]
        self.assertEqual(rows["AD01"], [[str(gross(lines))]])
        self.assertEqual(rows["AD05"], [[str(net(lines))]])
        self.assertEqual(rows["AD15"], [[str(net(drinks))]])
        self.assertEqual(rows["AD29"], [[len({line[0] for line in lines})]])
        margin = [[line[3], str(line[4] * (line[5] - line[6]))]
                  for line in lines if line[3] not in {"Чай", "Кружка"}]
        self.assertCountEqual(rows["AD02"], margin)
        self.assertEqual([Decimal(row[1]) if row[1] else None for row in rows["AD03"]],
                         [Decimal(value) if value else None for value in growth])
        self.assertEqual(rows["AD04"], [[str(lines[0][7][1])]])
        self.assertEqual(rows["AD11"][0], ["Север", str(gross(first_north))])
        self.assertEqual(rows["AD13"], [[str(gross(line for line in lines if line[1] == "Юг"))]])
        self.assertEqual(rows["AD14"], [[len(lines[0][7])]])
        self.assertEqual(rows["AD25"], [[str(sum((1 + (index + 1729) % 3) * 50
                                                for index in range(1, 121)))]])
        local = datetime.fromisoformat("2026-01-04T21:00+00:00").astimezone(ZoneInfo("Europe/Moscow"))
        self.assertEqual(local.isoformat(), "2026-01-05T00:00:00+03:00")
        self.assertEqual(rows["AD35"], [[str(lines[-1][7][0])]])
        self.assertEqual(rows["AD39"], [[str(gross(first_north) // len({line[0] for line in first_north}))]])

    def test_dirty_fixture(self):
        source = [(1, 15), (1, 15), (2, None), (3, 0), (None, 7)]
        rows = {case["id"]: case["rows"] for case in load("evaluation/cases.json")}
        self.assertEqual(rows["AD06"], [[len(source), sum(amount is not None for _, amount in source)]])
        self.assertEqual(rows["AD16"], [[1, sum(key == 1 for key, _ in source)]])
        self.assertEqual(rows["AD27"], [[sum(amount == 0 for _, amount in source)]])
        self.assertEqual(rows["AD36"], [[len({key for key, _ in source if key is not None})]])
