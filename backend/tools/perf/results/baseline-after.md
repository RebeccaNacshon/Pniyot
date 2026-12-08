הפלט הגולמי של `backend/tools/perf/measure.py --plans` אחרי תיקוני האינדקסים (המצב הסופי). שמות האופרטורים בתוכניות הם השמות של SQL Server.

שורות בטבלת Requests: 100000

| שאילתה | קריאות לוגיות | CPU (ms) | זמן כולל (ms) | תוכנית (אופרטורים עיקריים) |
|---|---:|---:|---:|---|
| רשימה: החדשות קודם, עמוד 1 | 63 | 2 | 2 | Top → Index Scan [IX_Requests_CreatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_CreatedAt]
Clustered Index Seek [PK_Requests]
```

| רשימה: החדשות קודם, עמוד 2,000 | 122,588 | 105 | 106 | Top → Index Scan [IX_Requests_CreatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_CreatedAt]
Clustered Index Seek [PK_Requests]
```

| רשימה: מיון לפי עדיפות, גבוהה קודם | 155 | 4 | 4 | Top → Index Scan [IX_Requests_Priority] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_Priority]
Clustered Index Seek [PK_Requests]
```

| רשימה: מיון לפי סטטוס | 64 | 4 | 4 | Top → Index Scan [IX_Requests_Status] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_Status]
Clustered Index Seek [PK_Requests]
```

| רשימה: מיון לפי עדכון אחרון | 64 | 6 | 6 | Top → Index Scan [IX_Requests_UpdatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_UpdatedAt]
Clustered Index Seek [PK_Requests]
```

| רשימה: מיון לפי כותרת | 65 | 8 | 8 | Top → Index Scan [IX_Requests_Title] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_Title]
Clustered Index Seek [PK_Requests]
```

| רשימה: ספירה (בלי סינון) | 140 | 14 | 13 | Stream Aggregate → Index Scan [IX_Requests_Priority] |

```
Compute Scalar
Stream Aggregate
Index Scan [IX_Requests_Priority]
```

| רשימה: סטטוס חדשה או בטיפול + עדיפות גבוהה | 486 | 9 | 9 | Top → Index Scan [IX_Requests_CreatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_CreatedAt]
Clustered Index Seek [PK_Requests]
```

| רשימה: ספירה לפי סטטוס + עדיפות | 115 | 10 | 9 | Stream Aggregate → Merge Interval → Sort → Concatenation → Constant Scan → Index Seek [IX_Requests_Status_Priority_CreatedAt] |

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

| רשימה: מטפל אחד, לפי עדכון אחרון | 1,798 | 6 | 6 | Top → Index Scan [IX_Requests_UpdatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_UpdatedAt]
Clustered Index Seek [PK_Requests]
```

| רשימה: שם ארגון מתחיל ב- | 836 | 6 | 6 | Top → Sort → Constant Scan → Index Seek [IX_Requests_OrganizationName] → Clustered Index Seek [PK_Requests] |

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

| חיפוש: LIKE '%perm%' (ספירה) | 2,196 | 588 | 587 | Stream Aggregate → Hash Match → Concatenation → Constant Scan → Index Seek [IX_Requests_Title] → Index Seek [IX_Requests_OrganizationName] |

```
Compute Scalar
Stream Aggregate
Hash Match
Concatenation
Nested Loops
Compute Scalar
Constant Scan
Index Seek [IX_Requests_Title]
Nested Loops
Compute Scalar
Constant Scan
Index Seek [IX_Requests_OrganizationName]
```

| חיפוש: LIKE '%perm%' (עמוד) | 651 | 5 | 5 | Top → Index Scan [IX_Requests_CreatedAt] → Clustered Index Seek [PK_Requests] |

```
Top
Nested Loops
Index Scan [IX_Requests_CreatedAt]
Clustered Index Seek [PK_Requests]
```

| חיפוש: Full-Text "perm*" (ספירה) | 140 | 42 | 47 | Stream Aggregate → Hash Match → Table-valued function → Index Scan [IX_Requests_Priority] |

```
Compute Scalar
Stream Aggregate
Hash Match
Table-valued function
Index Scan [IX_Requests_Priority]
```

| חיפוש: Full-Text "perm*" (עמוד) | 651 | 30 | 32 | Top → Index Scan [IX_Requests_CreatedAt] → Clustered Index Seek [PK_Requests] → Index Spool → Table-valued function |

```
Top
Nested Loops
Nested Loops
Index Scan [IX_Requests_CreatedAt]
Clustered Index Seek [PK_Requests]
Index Spool
Table-valued function
```

| סיכום: לפי סטטוס | 141 | 22 | 21 | Stream Aggregate → Index Scan [IX_Requests_Status] |

```
Compute Scalar
Stream Aggregate
Index Scan [IX_Requests_Status]
```

| סיכום: לפי עדיפות | 140 | 23 | 22 | Stream Aggregate → Index Scan [IX_Requests_Priority] |

```
Compute Scalar
Stream Aggregate
Index Scan [IX_Requests_Priority]
```

| סיכום: 5 המטפלים המובילים (עבודה פתוחה) | 785 | 31 | 30 | Top → Sort → Stream Aggregate → Index Seek [IX_Requests_AssignedTo_Status] |

```
Top
Sort
Compute Scalar
Stream Aggregate
Index Seek [IX_Requests_AssignedTo_Status]
```

