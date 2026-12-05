# UML · динамические модели

- [Подтверждение и конкурентный create](confirmation.puml)
- [Потеря ACK, повтор и выдача](recovery.puml)
- [Автомат состояний](reservation-state.puml)

Сохранённые статусы и guards заданы B03–B06. На state machine решение P1 вынесено во вложенные состояния CONFIRMED; эффективный EXPIRED до commit является результатом GET, переход в терминальное состояние фиксирует завершение Inventory.
