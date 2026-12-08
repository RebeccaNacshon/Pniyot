הפלט הגולמי של `backend/tools/perf/measure.py --plans` לפני תיקוני האינדקסים (ה-commit ‏`16afbb8`). שמות האופרטורים בתוכניות הם השמות של SQL Server.

שורות בטבלת Requests: 100000

| שאילתה | קריאות לוגיות | CPU (ms) | זמן כולל (ms) | תוכנית (אופרטורים עיקריים) |
|---|---:|---:|---:|---|
| רשימה: החדשות קודם, עמוד 1 | 2,412 | 252 | 43 | Top → Sort → Clustered Index Scan [PK_Requests] |

```
Top
Parallelism
Sort
Clustered Index Scan [PK_Requests]
```

| רשימה: החדשות קודם, עמוד 2,000 | 2,412 | 559 | 133 | Top → Sort → Clustered Index Scan [PK_Requests] |

```
Top
Parallelism
Sort
Clustered Index Scan [PK_Requests]
```

| רשימה: ספירה (בלי סינון) | 614 | 23 | 23 | Stream Aggregate → Index Scan [IX_Requests_CreatedAt] |

```
Compute Scalar
Stream Aggregate
Index Scan [IX_Requests_CreatedAt]
```

| רשימה: סטטוס חדשה או בטיפול + עדיפות גבוהה | 2,295 | 51 | 50 | Top → Sort → Clustered Index Scan [PK_Requests] |

```
Top
Sort
Clustered Index Scan [PK_Requests]
```

| רשימה: ספירה לפי סטטוס + עדיפות | 294 | 19 | 19 | Stream Aggregate → Merge Interval → Sort → Concatenation → Constant Scan → Index Seek [IX_Requests_Status_Priority_CreatedAt] |

```
Compute Scalar
Stream Aggregate
Nested Loops
Merge Interval
Sort
Compute Scalar
Concatenation
Compute Scalar
Constant Scan
Compute Scalar
Constant Scan
Index Seek [IX_Requests_Status_Priority_CreatedAt]
```

| רשימה: מטפל אחד, לפי עדכון אחרון | 2,295 | 36 | 36 | Top → Sort → Clustered Index Scan [PK_Requests] |

```
Top
Sort
Clustered Index Scan [PK_Requests]
```

| רשימה: שם ארגון מתחיל ב- | 836 | 9 | 8 | Top → Sort → Constant Scan → Index Seek [IX_Requests_OrganizationName] → Clustered Index Seek [PK_Requests] |

```
Top
Sort
Nested Loops
Nested Loops
Compute Scalar
Constant Scan
Index Seek [IX_Requests_OrganizationName]
Clustered Index Seek [PK_Requests]
```

| חיפוש: LIKE '%perm%' (ספירה) | 2,295 | 538 | 539 | Stream Aggregate → Clustered Index Scan [PK_Requests] |

```
Compute Scalar
Stream Aggregate
Clustered Index Scan [PK_Requests]
```

| חיפוש: LIKE '%perm%' (עמוד) | 2,295 | 593 | 596 | Top → Sort → Clustered Index Scan [PK_Requests] |

```
Top
Sort
Clustered Index Scan [PK_Requests]
```

| חיפוש: Full-Text "perm*" (ספירה) | 614 | 49 | 55 | Stream Aggregate → Hash Match → Table-valued function → Index Scan [IX_Requests_CreatedAt] |

```
Compute Scalar
Stream Aggregate
Hash Match
Table-valued function
Index Scan [IX_Requests_CreatedAt]
```

| חיפוש: Full-Text "perm*" (עמוד) | 2,295 | 51 | 55 | Top → Sort → Merge Join → Table-valued function → Clustered Index Scan [PK_Requests] |

```
Top
Sort
Merge Join
Table-valued function
Clustered Index Scan [PK_Requests]
```

| סיכום: לפי סטטוס | 654 | 25 | 24 | Stream Aggregate → Index Scan [IX_Requests_Status_Priority_CreatedAt] |

```
Compute Scalar
Stream Aggregate
Index Scan [IX_Requests_Status_Priority_CreatedAt]
```

| סיכום: לפי עדיפות | 654 | 32 | 31 | Hash Match → Index Scan [IX_Requests_Status_Priority_CreatedAt] |

```
Compute Scalar
Hash Match
Index Scan [IX_Requests_Status_Priority_CreatedAt]
```

| סיכום: 5 המטפלים המובילים (עבודה פתוחה) | 784 | 31 | 30 | Top → Sort → Stream Aggregate → Index Seek [IX_Requests_AssignedTo_Status] |

```
Top
Sort
Compute Scalar
Stream Aggregate
Index Seek [IX_Requests_AssignedTo_Status]
```

