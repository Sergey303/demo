# Service Booking

Original portfolio sample for appointment scheduling. Synthetic users only. Generated Admin is internal, separate from business owners.

## Entity BookingAccount

Table: BookingAccounts
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| FirstName | string | true | false | 80 |
| LastName | string | true | false | 80 |
| Phone | string | true | false | 20 |

| Name | Properties | Unique |
| --- | --- | --- |
| UX_BookingAccounts_Phone | Phone | true |

## AccessPolicy:BookingAccount

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |

## Entity Business

Table: Businesses
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| OwnerAccountId | Guid | true | false |  |
| Name | string | false | false | 140 |
| Slug | string | true | false | 80 |
| TimeZoneId | string | true | false | 80 |

| Navigation | Target | ForeignKey | Required | Inverse |
| --- | --- | --- | --- | --- |
| OwnerAccount | BookingAccount | OwnerAccountId | true | Businesses |

| Name | Properties | Unique |
| --- | --- | --- |
| UX_Businesses_OwnerAccount | OwnerAccountId | true |
| UX_Businesses_Slug | Slug | true |

## AccessPolicy:Business

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |

## Entity ScheduleRule

Table: ScheduleRules
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| BusinessId | Guid | true | false |  |
| Weekday | int | true | false |  |
| StartMinute | int | true | false |  |
| EndMinute | int | true | false |  |
| Capacity | int | true | false |  |
| Mode | string | true | false | 16 |

| Navigation | Target | ForeignKey | Required | Inverse |
| --- | --- | --- | --- | --- |
| Business | Business | BusinessId | true | ScheduleRules |

| Name | Properties | Unique |
| --- | --- | --- |
| IX_ScheduleRules_Business_Weekday | BusinessId, Weekday | false |

## AccessPolicy:ScheduleRule

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |

## Entity BookingSlot

Table: BookingSlots
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| BusinessId | Guid | true | false |  |
| StartsAtUtc | DateTime | true | false |  |
| Capacity | int | true | false |  |
| Mode | string | true | false | 16 |
| IsOpen | bool | true | false |  |

| Navigation | Target | ForeignKey | Required | Inverse |
| --- | --- | --- | --- | --- |
| Business | Business | BusinessId | true | Slots |

| Name | Properties | Unique |
| --- | --- | --- |
| UX_BookingSlots_Business_Start | BusinessId, StartsAtUtc | true |

## AccessPolicy:BookingSlot

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |

## Entity Booking

Table: Bookings
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| SlotId | Guid | true | false |  |
| ClientAccountId | Guid | true | false |  |
| Status | string | true | false | 20 |
| CreatedAtUtc | DateTime | true | false |  |
| CancelledAtUtc | DateTime | false | false |  |

| Navigation | Target | ForeignKey | Required | Inverse |
| --- | --- | --- | --- | --- |
| Slot | BookingSlot | SlotId | true | Bookings |
| ClientAccount | BookingAccount | ClientAccountId | true | Bookings |

| Name | Properties | Unique |
| --- | --- | --- |
| UX_Bookings_Slot_Client | SlotId, ClientAccountId | true |
| IX_Bookings_Client | ClientAccountId | false |

## AccessPolicy:Booking

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |

## Entity WebhookDelivery

Table: WebhookDeliveries
Namespace: Demo.ServiceBooking
RestOperations: List, Get

| Property | Type | Required | Key | MaxLength |
| --- | --- | --- | --- | --- |
| Id | Guid | true | true |  |
| BookingId | Guid | true | false |  |
| EventType | string | true | false | 50 |
| Status | string | true | false | 20 |
| PayloadJson | string | true | false | 4000 |
| Attempts | int | true | false |  |
| NextAttemptAtUtc | DateTime | true | false |  |
| CreatedAtUtc | DateTime | true | false |  |

| Navigation | Target | ForeignKey | Required | Inverse |
| --- | --- | --- | --- | --- |
| Booking | Booking | BookingId | true | WebhookDeliveries |

| Name | Properties | Unique |
| --- | --- | --- |
| IX_WebhookDeliveries_Status_NextAttempt | Status, NextAttemptAtUtc | false |

## AccessPolicy:WebhookDelivery

| Action | SubjectKind | Subjects | Scope | OwnerField |
| --- | --- | --- | --- | --- |
| Read | Role | Admin | All |  |
