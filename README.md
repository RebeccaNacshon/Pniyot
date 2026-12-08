# Pniyot

מערכת לניהול פניות של ארגונים ומעסיקים. היא בנויה לעבודה של משתמשים רבים במקביל, על יותר מ-100,000 פניות.

- **חיפוש וסינון בשרת.** המשתמשים מחפשים, מסננים, ממיינים ומדפדפים, והכול מתבצע בשרת.
- **שינוי סטטוס בלי דריסות.** אפשר לשנות סטטוס של פנייה אחת או של עד 100 בבת אחת, ומשתמש אחד לא ידרוס את השינוי של אחר.
- **סיכומים והיסטוריה.** המשתמשים רואים נתוני סיכום, ובלחיצה על פנייה את כל הפרטים שלה ואת היסטוריית השינויים.
- **כניסה עם משתמש וסיסמה.** כל משתמש נכנס עם שם משתמש וסיסמה משלו, וכל שינוי נרשם על שמו.

הממשק בעברית, מימין לשמאל.

זה המסמך היחיד של הפרויקט. הוא מסביר איך מריצים את המערכת, איך היא בנויה, באילו טכנולוגיות היא משתמשת ולמה,
ומה עושה כל רכיב בקוד, צעד אחר צעד.

| | |
|---|---|
| **שרת** | ‏ASP.NET Core 10, ‏EF Core 10, ‏SQL Server 2022 עם Full-Text Search, ‏Redis (`HybridCache`), ‏JWT |
| **לקוח** | ‏Angular 22 (standalone, zoneless, signals + RxJS), ‏Angular Material (`mat-table`), עברית ומימין לשמאל |
| **בדיקות** | 104 בדיקות אוטומטיות: 48 יחידה, 21 אינטגרציה מול SQL Server אמיתי, 26 בלקוח, ו-9 בדיקות קצה-לקצה בדפדפן (Playwright). רצות ב-CI בכל push |
| **הרצה** | `docker compose up --build`: ‏SQL Server, ‏Redis, טעינת נתונים, שני מופעי API, ‏nginx והלקוח |

### צילומי מסך

**רשימת הפניות:** סיכומים, סינון בשרת, ושלוש פניות שנבחרו להעברת סטטוס מרוכזת.

![רשימת הפניות עם סינון ובחירה מרובה](docs/screenshots/requests.png)

**פרטי פנייה:** כל השדות, התיאור, והיסטוריית הסטטוסים עם שם מי ששינה.

![חלון פרטי פנייה עם היסטוריית סטטוסים](docs/screenshots/details.png)

**מסך הכניסה:** משתמשי ההדגמה והסיסמה מופיעים בו.

![מסך הכניסה](docs/screenshots/login.png)

## תוכן העניינים

1. [הרצה](#1-הרצה)
2. [טכנולוגיות וגרסאות](#2-טכנולוגיות-וגרסאות)
3. [ארכיטקטורה](#3-ארכיטקטורה)
4. [מסד הנתונים והאינדקסים](#4-מסד-הנתונים-והאינדקסים)
5. [ה-API](#5-ה-api)
6. [מקביליות, היסטוריה ועדכון מרוכז](#6-מקביליות-היסטוריה-ועדכון-מרוכז)
7. [מטמון](#7-מטמון)
8. [ביצועים](#8-ביצועים)
9. [הקוד צעד אחר צעד: השרת](#9-הקוד-צעד-אחר-צעד-השרת)
10. [הקוד צעד אחר צעד: הלקוח](#10-הקוד-צעד-אחר-צעד-הלקוח)
11. [הקוד צעד אחר צעד: Docker, ‏nginx ו-CI](#11-הקוד-צעד-אחר-צעד-docker-nginx-ו-ci)
12. [בדיקות אוטומטיות](#12-בדיקות-אוטומטיות)
13. [החלטות טכנולוגיות וחלופות](#13-החלטות-טכנולוגיות-וחלופות)
14. [מגבלות ומה אפשר לשפר](#14-מגבלות-ומה-אפשר-לשפר)
15. [תוכנית עבודה](#15-תוכנית-עבודה)
16. [מיפוי לדרישות המבחן](#16-מיפוי-לדרישות-המבחן)

---

## 1. הרצה

### הכול ב-Docker

צריך רק Docker.

```bash
docker compose up --build
```

| כתובת | מה יש שם |
|---|---|
| http://localhost:8080 | האפליקציה |
| http://localhost:8080/scalar | סייר ה-API: אפשר לנסות כל נקודת קצה |
| http://localhost:8080/openapi/v1.json | מסמך OpenAPI 3.1 |
| http://localhost:8080/health/ready | בדיקת מוכנות: SQL Server ו-Redis זמינים |

נכנסים עם אחד ממשתמשי ההדגמה. **לכולם אותה סיסמה: `Pniyot2026!`** (הפרטים מופיעים גם במסך הכניסה).

| שם משתמש | שם מלא |
|---|---|
| `dana` | Dana Levi |
| `yossi` | Yossi Cohen |
| `noa` | Noa Mizrahi |
| `avi` | Avi Peretz |

ה-Seeder יוצר אותם. הסיסמה נשמרת במסד רק כ-hash (פרק 5).

בסייר ה-API (`/scalar`) מריצים קודם את `POST /api/v1/auth/login` עם אחד המשתמשים, מעתיקים את `accessToken`
מהתשובה ומדביקים אותו בשדה ה-Bearer שבחלק Authentication. משם כל הקריאות נשלחות עם הטוקן.

ההפעלה הראשונה בונה את האימג'ים וטוענת 100,000 פניות. זה לוקח בערך דקה. על Mac עם Apple Silicon זה לוקח יותר,
כי SQL Server רץ שם באמולציית x86. בכל תשובה יש כותרת `X-Instance`, שמראה איזה משני מופעי ה-API ענה.

הסדר שבו הקונטיינרים עולים:

1. `sqlserver` עולה, ובדיקת הבריאות שלו עוברת רק כשכל המסדים שבו ONLINE.
2. `seeder` מריץ את המיגרציות, יוצר את משתמשי ההדגמה, טוען 100,000 פניות ויוצא.
3. `redis` עולה במקביל ל-SQL Server.
4. שני מופעי `api` עולים רק אחרי שה-seeder הצליח ו-Redis בריא.
5. `web` (nginx עם הלקוח) מקבל את הבקשות בפורט 8080.

### לפיתוח מקומי

צריך: ‏.NET SDK 10, ‏Node 24, ‏Docker.

```bash
docker compose up -d sqlserver redis
```

```bash
cd backend && dotnet run --project tools/Pniyot.Seeder -- --count 100000
```

```bash
cd backend && dotnet run --project src/Pniyot.Api --launch-profile http
```

```bash
cd frontend && npm ci && npm start
```

ה-API מאזין בכתובת http://localhost:5080, והלקוח בכתובת http://localhost:4200. הלקוח מעביר את `/api` ל-API.

| פרמטר של ה-Seeder | ברירת מחדל | מה הוא עושה |
|---|---|---|
| `--count` | `100000` | מספר הפניות |
| `--seed` | `42` | אותו seed נותן בדיוק אותם נתונים |
| `--reset` | כבוי | מוחק את הנתונים הקיימים וטוען מחדש |
| `--anchor` | היום (UTC) | התאריך המאוחר ביותר בנתונים |

### הרצת הבדיקות

```bash
docker compose build sqlserver
```

```bash
cd backend && dotnet test
```

```bash
cd frontend && npm run test:ci
```

בדיקות הקצה-לקצה (Playwright) רצות מול המערכת המלאה, ולכן קודם מפעילים אותה:

```bash
docker compose up --build -d
```

```bash
cd automation && npm ci && npx playwright install chromium && npm test
```

‏`npm run test:headed` מריץ אותן עם חלון דפדפן גלוי. כתובת אחרת: `BASE_URL=http://host:port npm test`.

בדיקות האינטגרציה מפעילות קונטיינר SQL Server משלהן (Testcontainers), מהאימג' שהפקודה הראשונה בונה.
אם אין גישה ל-Docker Hub, מגדירים `TESTCONTAINERS_RYUK_DISABLED=true`.

### תקלות נפוצות

| תסמין | סיבה | פתרון |
|---|---|---|
| ה-API לא עולה ו-`seeder` נכשל | SQL Server עוד לא סיים לעלות | ה-Seeder מנסה שוב כל 5 שניות במשך דקה. אם זה לא עוזר: `docker compose up seeder` |
| פורט 1433 או 8080 תפוס | שירות אחר על המחשב | עוצרים את השירות, או משנים את `ports` ב-`docker-compose.yml` |
| החיפוש לא מוצא פנייה שהכותרת שלה שונתה הרגע | אינדקס ה-Full-Text מתעדכן ברקע | מחכים כמה שניות |

---

## 2. טכנולוגיות וגרסאות

| רכיב | גרסה | למה הוא כאן |
|---|---|---|
| ‏.NET / ASP.NET Core | 10 (LTS) | ה-API: Controllers, DI, ‏ProblemDetails, ‏OpenAPI |
| EF Core | 10.0.15 | גישה למסד: LINQ שמתורגם ל-SQL, מיגרציות, `rowversion` כאסימון מקביליות |
| SQL Server | 2022 Developer + `mssql-server-fts` | מסד יחסי עם `rowversion`, תוכניות ביצוע ו-Full-Text Search |
| Redis | 7 | המטמון המשותף לשני מופעי ה-API |
| `HybridCache` | 10.11 | מטמון דו-שכבתי (זיכרון + Redis) עם הגנה מפני stampede |
| JWT Bearer | 10.0.15 | הזדהות: טוקן חתום שכל מופע API יכול לאמת לבד |
| FluentValidation | 12.2 | בדיקת קלט עם הודעה לכל שדה |
| Serilog | 10 | לוגים מובנים |
| Scalar | 3.4 | ממשק לנסות את ה-API מתוך מסמך ה-OpenAPI |
| xUnit · Testcontainers | 2.9 · 4.17 | בדיקות יחידה ואינטגרציה מול SQL Server אמיתי |
| Bogus | 35 | נתוני בדיקה מציאותיים ודטרמיניסטיים |
| Node · Angular · Angular Material | 24 · 22.3 · 22.3 | הלקוח, הטבלה (`mat-table`), רכיב הדפדוף, החלונות |
| RxJS | 7 | השהיית החיפוש וביטול בקשות ישנות |
| Vitest | 5 | בדיקות הלקוח |
| Playwright | 1.65 | בדיקות קצה-לקצה בדפדפן אמיתי (Chromium), מול המערכת ב-Docker |
| Three.js | 0.187 | תצוגה תלת־ממדית של הסטטוסים, נטענת בנפרד |
| nginx | 1.29 | מגיש את הלקוח ומאזן עומסים בין שני מופעי ה-API |
| GitHub Actions | | CI: בנייה, בדיקות ואימג'ים |

---

## 3. ארכיטקטורה

### המערכת בזמן ריצה

```
                 דפדפן (Angular)
                       │  http://localhost:8080
                       ▼
               ┌───────────────┐
               │  web (nginx)  │  מגיש את הלקוח, ומעביר את /api
               └───────┬───────┘
            ┌──────────┴──────────┐   איזון עומסים (round robin)
            ▼                     ▼
      ┌──────────┐          ┌──────────┐
      │  api #1  │          │  api #2  │   אותו אימג', בלי מצב פנימי
      └────┬─────┘          └────┬─────┘
           ├──────────┬──────────┤
           ▼          ▼          ▼
     ┌───────────┐ ┌───────┐
     │ SQL Server│ │ Redis │   המסד: מקור האמת. Redis: הסיכום במטמון.
     └───────────┘ └───────┘
```

שני מופעי API רצים מאחורי nginx, כדי להראות שהמערכת נכונה גם כשיש כמה שרתים:

- **המקביליות** נאכפת במסד הנתונים, ולא בזיכרון של מופע אחד.
- **המטמון** משותף לכל המופעים דרך Redis.

### שכבות השרת

```
backend/src/
  Pniyot.Domain          הפנייה, המשתמש, הסטטוסים, זרימת העבודה, אירועי דומיין. בלי שום תלות.
  Pniyot.Application     שירותי קריאה וכתיבה, הכניסה, DTOs, בדיקות קלט, ממשקים (DbContext, מטמון, משתמש, hash, טוקן).
  Pniyot.Infrastructure  EF Core, מיגרציות, מיירט ההיסטוריה, החיפוש, המטמון, ה-hash של הסיסמאות.
  Pniyot.Api             Controllers, ‏JWT, טיפול בשגיאות, הרכבת התלויות, Program.cs.
```

התלויות מצביעות פנימה: `Api → Infrastructure → Application → Domain`.

- **הדומיין** לא מכיר את EF ולא את HTTP, ולכן אפשר לבדוק את זרימת העבודה בלי מסד.
- **שכבת ה-Application** מגדירה ממשקים, ו-Infrastructure מממשת אותם.

כך אפשר להחליף את מימוש החיפוש או המטמון בלי לגעת בלוגיקה.

### מבנה התיקיות

```
backend/                       כל קוד ה-.NET
  Pniyot.sln
  Directory.Build.props        הגדרות לכל הפרויקטים: net10.0, nullable, אזהרות כשגיאות
  Directory.Packages.props     גרסאות כל החבילות במקום אחד
  src/                         ארבע השכבות
  tests/
    Pniyot.UnitTests
    Pniyot.IntegrationTests
  tools/
    Pniyot.Seeder              טעינת 100,000 פניות
    perf/                      measure.py, ‏load.py, ותוצאות המדידה ב-results/
  docker/sqlserver/            אימג' SQL Server עם Full-Text
frontend/                      כל קוד ה-Angular
  nginx/default.conf
  src/app/
    core/                      הזדהות (שירות, interceptor, ‏guard), ‏HTTP interceptors, הודעות, תרגום רכיבי Material
    api/                       טיפוסי ה-API
    shared/                    תוויות בעברית, תג סטטוס, מצבי "ריק" ו"שגיאה"
    features/login/            מסך הכניסה
    features/requests/
      data-access/             RequestsApi (רק HTTP), ‏RequestsStore (מצב ו-RxJS), השאילתה ↔ הכתובת
      ui/                      מסננים, טבלה, כרטיסי סיכום, חלון פרטי הפנייה, חלונות
      requests-page.ts         הרכיב שמחבר הכול
docker-compose.yml
.github/workflows/ci.yml
tools/github/                  סקריפט שהופך את תוכנית העבודה ל-GitHub Issues
automation/                    בדיקות קצה-לקצה ב-Playwright (TypeScript)
```

### מה קורה בבקשה אחת: שינוי סטטוס

1. המשתמש בוחר סטטוס חדש בחלון. הלקוח שולח `PATCH /api/v1/requests/42/status` עם
   `{ "status": "InProgress", "expectedVersion": 81234 }`, ו-`auth.interceptor` מוסיף `Authorization: Bearer <token>`.
2. ‏nginx מעביר את הבקשה לאחד משני מופעי ה-API.
3. ‏JWT Bearer בודק את החתימה ואת התוקף של הטוקן. בלי טוקן תקין התשובה היא 401.
   ‏`ClaimsCurrentUser` לוקח מהטוקן את שם המשתמש, וזה השם שיירשם בהיסטוריה.
4. ‏`FluentValidationFilter` בודק את הגוף. סטטוס לא מוכר מחזיר 400.
5. ‏`RequestsController.ChangeStatus` קורא ל-`StatusChangeService.ChangeStatusAsync`.
6. השירות טוען את הפנייה. אם היא לא קיימת, התשובה היא 404.
7. אם `expectedVersion` שונה מהגרסה שבמסד, התשובה היא 409.
8. ‏`Request.ChangeStatus` בודק את זרימת העבודה. מעבר אסור מחזיר 422.
   מעבר מותר מעדכן את `Status` ואת `UpdatedAt`, ומעלה אירוע `RequestStatusChanged`.
9. ‏`SaveChangesAsync` מפעיל את `StatusChangeAuditInterceptor`, שהופך את האירוע לשורת היסטוריה.
   ‏EF שולח `UPDATE … WHERE Id = @id AND RowVersion = @v` ו-`INSERT` להיסטוריה, באותה טרנזקציה.
10. אם מישהו אחר שמר באותו רגע, ה-`UPDATE` לא מעדכן אף שורה. EF זורק `DbUpdateConcurrencyException`,
   ההיסטוריה שהמתינה נמחקת, והתשובה היא 409.
11. אחרי שמירה מוצלחת, הסיכום נמחק מ-Redis, והתשובה היא 200 עם הפנייה המעודכנת והגרסה החדשה.
12. בלקוח, החלון נסגר והטבלה מתעדכנת. בתשובת 409, החלון מציג את הגרסה העדכנית ונותן לבחור שוב.

---

## 4. מסד הנתונים והאינדקסים

### הטבלאות

**`Requests`**

| עמודה | סוג | הערה |
|---|---|---|
| `Id` | `int identity` | מפתח ראשי ואינדקס מקובץ |
| `Title` | `nvarchar(200)` | חובה |
| `OrganizationName` | `nvarchar(200)` | חובה |
| `Description` | `nvarchar(2000)` | התיאור המלא. נטען רק בחלון הפרטים, לא ברשימה |
| `Status` | `tinyint` | 1–4, עם אילוץ check |
| `Priority` | `tinyint` | 1–3, עם אילוץ check. מיון לפי המספר נותן נמוכה < בינונית < גבוהה |
| `AssignedTo` | `nvarchar(100)` | יכול להיות ריק |
| `CreatedAt`, ‏`UpdatedAt` | `datetime2(3)` | UTC, דיוק של אלפית שנייה |
| `RowVersion` | `rowversion` | SQL Server מעלה אותו בכל עדכון. נחשף ללקוח כ-`version` |

**`RequestStatusChanges`** (ההיסטוריה): `Id`, `RequestId`, `PreviousStatus`, `NewStatus`, `ChangedAt`, `ChangedBy`.

**`Users`**: `Id`, ‏`UserName` (ייחודי, אותיות קטנות), ‏`DisplayName`, ‏`PasswordHash`. הסיסמה עצמה לא נשמרת בשום מקום.

### האינדקסים, ולמה כל אחד קיים

| אינדקס | מפתח | משרת את |
|---|---|---|
| `IX_Requests_CreatedAt` | `(CreatedAt DESC, Id DESC)` | עמוד ברירת המחדל "החדשות קודם" וטווח תאריכים: קוראים 20 שורות ועוצרים |
| `IX_Requests_Status_Priority_CreatedAt` | `(Status, Priority, CreatedAt DESC, Id DESC)` | סינון לפי סטטוס ועדיפות, ממוין כבר לפי תאריך |
| `IX_Requests_AssignedTo_Status` | `(AssignedTo, Status)` | סינון לפי מטפל; חישוב 5 המטפלים העמוסים |
| `IX_Requests_OrganizationName` | `(OrganizationName)` | סינון לפי תחילית של שם הארגון, ומיון לפיו |
| `IX_Requests_Priority`, ‏`_Status`, ‏`_UpdatedAt`, ‏`_Title` | עמודה אחת | מיון לפי כל עמודה בשני הכיוונים. הספירות לפי סטטוס ועדיפות נקראות מהאינדקס הצר ולא מהטבלה |
| `IX_RequestStatusChanges_RequestId_ChangedAt` | `(RequestId, ChangedAt)` | היסטוריה של פנייה אחת, ב-seek אחד |
| `IX_Users_UserName` (ייחודי) | `(UserName)` | מציאת המשתמש בכניסה; אין שני משתמשים עם אותו שם |
| Full-Text על `Title`, ‏`OrganizationName` | | חיפוש מילים ותחיליות של מילים |

**למה `Id` מופיע במפתח במפורש?** כל מיון מקבל `Id` כשובר שוויון, כדי שהדפדוף יהיה יציב (אותה שורה לא מופיעה בשני עמודים).
SQL Server מוסיף את `Id` לכל אינדקס, אבל בסדר עולה. השאילתה מבקשת `CreatedAt DESC, Id DESC`, וההבדל הזה בלבד
גרם לסריקה מלאה ומיון בכל עמוד. כשהכיוון נכתב במפורש, הבעיה נעלמה (פרק 8).

### איך נמנעת טעינה של כל הנתונים לזיכרון

- **השאילתה נבנית ומתבצעת ב-SQL.** כל המסננים, המיון והדפדוף נבנים על `IQueryable` ומתורגמים לפקודת SQL אחת
  עם `WHERE`, ‏`ORDER BY` ו-`OFFSET … FETCH`. מהמסד חוזרות רק השורות של העמוד.
- **רק העמודות הדרושות.** הטלה עם `Select` ישירות ל-`RequestDto` שולפת רק את העמודות האלה, ו-`AsNoTracking` חוסך את מעקב השינויים.
- **ספירה במסד.** הספירה הכוללת היא `COUNT(*)` נפרד עם אותם תנאים.
- **סיכומים במסד.** הסיכומים הם `GROUP BY` במסד, ומחזירים כמה שורות בלבד.
- **אין דרך לבקש הכול.** `pageSize` מוגבל ל-100, ובקשה גדולה יותר מקבלת 400.

---

## 5. ה-API

נתיב הבסיס הוא `/api/v1`. כל נקודות הקצה של הפניות דורשות טוקן (בלי טוקן: 401). כל שגיאה מוחזרת כ-`application/problem+json` (RFC 9457), עם `traceId` ועם כותרת והסבר בעברית.

| שיטה ונתיב | מה זה עושה | קודים |
|---|---|---|
| `POST /auth/login` | `{ userName, password }`. מחזיר `{ accessToken, expiresAt, userName, displayName }` | 200, ‏400, ‏401 |
| `GET /requests` | עמוד של פניות. פרמטרים: `search`, ‏`status` (כמה ערכים), ‏`priority` (כמה ערכים), ‏`organizationName` (תחילית), ‏`assignedTo`, ‏`createdFrom`, ‏`createdTo`, ‏`sortBy`, ‏`sortDirection`, ‏`page`, ‏`pageSize` (עד 100) | 200, ‏400 |
| `GET /requests/{id}` | פנייה אחת עם כל הפרטים, כולל התיאור (`RequestDetailsDto`) | 200, ‏404 |
| `GET /requests/{id}/history` | היסטוריית הסטטוסים, מהישן לחדש | 200, ‏404 |
| `GET /requests/summary` | ספירה לפי סטטוס, ספירה לפי עדיפות, 5 המטפלים עם הכי הרבה פניות פתוחות. במטמון | 200 |
| `GET /requests/workflow` | לכל סטטוס, לאילו סטטוסים מותר לעבור | 200 |
| `PATCH /requests/{id}/status` | `{ status, expectedVersion }` | 200, ‏400, ‏404, ‏**409**, ‏**422** |
| `POST /requests/status/bulk` | `{ status, items: [{ id, expectedVersion }] }`, עד 100 פריטים | 200 עם תוצאה לכל פריט, ‏400 |

אפשר למיין לפי `CreatedAt`, ‏`UpdatedAt`, ‏`Priority`, ‏`Status`, ‏`Title` או `OrganizationName`, בכיוון `Asc` או `Desc`.

### הזדהות

1. המשתמש מזין שם משתמש וסיסמה במסך הכניסה. הלקוח שולח `POST /api/v1/auth/login`.
2. ‏`AuthService` מחפש את המשתמש ובודק את הסיסמה מול ה-hash שבמסד (`Pbkdf2PasswordHasher`: ‏PBKDF2-SHA256,
   ‏100,000 סבבים, salt אקראי לכל משתמש, השוואה בזמן קבוע). משתמש שלא קיים וסיסמה שגויה מקבלים אותה תשובה, 401,
   כדי שלא אפשר יהיה לגלות אילו שמות משתמש קיימים.
3. בהצלחה, `JwtTokenService` מחזיר טוקן JWT חתום (HMAC-SHA256) עם שם המשתמש והשם המלא, בתוקף ל-8 שעות.
4. הלקוח שומר את הטוקן ושולח אותו בכל קריאה בכותרת `Authorization: Bearer`.
5. כל מופע API מאמת את הטוקן לבד, עם אותו מפתח (`Jwt:SigningKey`). אין צורך במצב משותף בין המופעים.
6. מי ששינה פנייה נלקח מהטוקן החתום, ולא מערך שהלקוח שולח, ולכן אי אפשר לרשום שינוי על שם של מישהו אחר.

ההגדרות ב-`Jwt` ב-`appsettings.json`. המפתח חייב להיות לפחות 32 תווים, אחרת ה-API לא עולה.
המפתחות שב-`appsettings.Development.json` וב-`docker-compose.yml` מיועדים לפיתוח בלבד; בסביבה אמיתית המפתח מגיע מ-secret.

תשובת 409 לדוגמה:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "הפנייה שונתה על ידי משתמש אחר",
  "status": 409,
  "currentStatus": "InProgress",
  "currentVersion": 81240,
  "traceId": "00-…"
}
```

---

## 6. מקביליות, היסטוריה ועדכון מרוכז

### זרימת העבודה

```
New ──► InProgress ◄──► Waiting
 │          │              │
 └──────────┴──────────────┴──► Completed   (סופי)
```

מ-`New` אפשר לעבור ל-`InProgress` או ל-`Completed`. בין `InProgress` ל-`Waiting` אפשר לעבור בשני הכיוונים,
ומשניהם אפשר לעבור ל-`Completed`. אי אפשר לעבור מ-`Completed` לשום מקום.
הטבלה מוגדרת פעם אחת, ב-`StatusTransitions`. השרת אוכף אותה, ומגיש אותה ללקוח ב-`GET /workflow`,
כך שללקוח אין עותק משלו שיכול להתיישן.

### מקביליות אופטימית

כל פנייה מגיעה ללקוח עם `version`, שהוא ה-`rowversion` של השורה. בשינוי סטטוס הלקוח מחזיר אותו כ-`expectedVersion`.

1. **בדיקה בשירות:** הגרסה שנטענה שונה מ-`expectedVersion`. מישהו שינה את הפנייה מאז שהמשתמש ראה אותה,
   והתשובה היא 409 עם הסטטוס והגרסה הנוכחיים.
2. **בדיקה במסד:** EF שולח `UPDATE Requests SET … WHERE Id = @id AND RowVersion = @v`.
   אם שני משתמשים קראו את אותה גרסה ושמרו באותה אלפית שנייה, רק אחד מהם יעדכן שורה. השני יקבל
   `DbUpdateConcurrencyException`, וממנה 409.

הבדיקה השנייה נאכפת במסד, ולכן היא נכונה גם עם כמה מופעי API: אין Lost Update.

`UpdatedAt` נקבע בדומיין, באותה פעולה שמשנה את הסטטוס. את `RowVersion` מעלה SQL Server בכל `UPDATE`.
שניהם תמיד משתנים יחד.

**שתי בדיקות האינטגרציה שמוכיחות את זה:**

- `Concurrent_updates_with_the_same_version_let_exactly_one_win`: שתי בקשות HTTP במקביל עם אותה גרסה.
- `Many_users_updating_the_same_request_at_once_produce_one_winner_and_one_audit_row`: 20 משתמשים שולחים
  באותו רגע עדכון לאותה פנייה, עם אותה גרסה. בדיוק אחד מקבל 200, ‏19 מקבלים 409, ונכתבת שורת היסטוריה אחת.

### היסטוריה

כש-`Request.ChangeStatus` מצליח, הוא מוסיף לפנייה אירוע `RequestStatusChanged`. ‏`StatusChangeAuditInterceptor`
רץ לפני כל `SaveChanges`, הופך כל אירוע לשורה ב-`RequestStatusChanges`, והשורה נשמרת באותה טרנזקציה.
שינוי בלי שורת היסטוריה, או שורת היסטוריה בלי שינוי, לא יכולים לקרות.

אם השמירה נכשלת, המיירט מסיר את שורות ההיסטוריה שהמתינו. EF לא קורא ל-`SaveChangesFailed`
בהתנגשות מקביליות, ולכן המיירט מטפל גם ב-`ThrowingConcurrencyException`. בדיקת אינטגרציה תפסה את זה.

### עדכון מרוכז: הצלחה חלקית

`POST /status/bulk` מקבל עד 100 פריטים, וכל אחד עם הגרסה שלו.

- **קלט שגוי כמכלול נדחה לפני שנוגעים במסד.** יותר מ-100 פריטים, רשימה ריקה, מזהה כפול או סטטוס לא מוכר
  מחזירים 400.
- **כל פריט מבוצע בנפרד**, עם `SaveChanges` משלו (כלומר טרנזקציה משלו עם שורת ההיסטוריה שלו).
- **התשובה היא תמיד 200**, עם ספירות ועם תוצאה לכל פריט:

```json
{
  "status": "Completed", "requested": 3, "succeeded": 1, "failed": 2,
  "results": [
    { "id": 10,    "outcome": "Updated",  "version": 81300, "currentStatus": "Completed", "error": null },
    { "id": 11,    "outcome": "Conflict", "version": 81299, "currentStatus": "Waiting",   "error": "…" },
    { "id": 99999, "outcome": "NotFound", "version": null,  "currentStatus": null,        "error": "…" }
  ]
}
```

`version` ו-`currentStatus` הם תמיד המצב הנוכחי של הפנייה: אחרי עדכון מוצלח, או המצב שבגללו העדכון נכשל.

**למה הצלחה חלקית ולא הכול-או-כלום:**

- **הפניות לא תלויות זו בזו.** כשבוחרים 100 פניות, סביר שעמית שינה אחת מהן בינתיים. הכול-או-כלום היה זורק
  99 שינויים תקינים בגלל אחד, והמשתמש היה צריך לגלות איזה מהם ולנסות שוב.
- **טרנזקציה אחת על 100 שורות** גם מחזיקה נעילות זמן רב יותר.
- **הממשק מראה מה נכשל.** הוא מציג חלון עם התוצאה של כל פריט.

---

## 7. מטמון

| שאלה | תשובה |
|---|---|
| מה נשמר? | רק הסיכום (`GET /summary`): שלוש שאילתות `GROUP BY` על כל הטבלה |
| למה דווקא הוא? | הוא נטען בכל כניסה למסך, הוא זהה לכל המשתמשים, ומותר לו להיות ישן בכמה שניות. הרשימה עצמה לא במטמון: יש לה אינסוף צירופי מסננים, המשתמש מצפה לראות את השינוי שלו מיד, והיא כבר מהירה בזכות האינדקסים |
| איפה? | ‏`HybridCache` מעל Redis, תחת המפתח `pniyot:requests:summary:v2:<generation>`. ה-generation הנוכחי שמור במפתח `pniyot:requests:summary:generation` |
| כמה זמן? | דקה ב-Redis. במופע יחיד (פיתוח ובדיקות) יש גם עותק בזיכרון ל-10 שניות. ההגדרה ב-`Cache:Summary` ב-`appsettings.json` |
| ביטול | אחרי כל שינוי סטטוס מוצלח, בודד או מרוכז, `StatusChangeService` מתחיל generation חדש. הקריאה הבאה מחפשת מפתח שעוד לא קיים, ומחשבת סיכום עדכני. המפתח הישן פשוט פג אחרי דקה |
| כמה מופעים | ב-docker-compose רצים שני מופעים, וה-L1 כבוי שם (`Cache__Summary__LocalExpiration: "00:00:00"`). כל המופעים קוראים מאותו Redis, ולכן מחיקה במופע אחד נראית מיד בשני |
| אם Redis נופל? | ‏`HybridCache` חוזר למסד. מחיקה שנכשלה נרשמת בלוג ולא מכשילה את שינוי הסטטוס, והתפוגה של דקה מתקנת את המצב |
| שקיפות | התשובה כוללת `generatedAt`. כרטיס הסיכום מציג אותו, וכותב שהסיכום מגיע מהמטמון |

### למה Redis

המערכת רצה בשני מופעי API מאחורי nginx, ו-nginx מחלק את הבקשות ביניהם בסבב. לכל מופע יש זיכרון משלו.

- **בלי Redis** (מטמון בזיכרון בלבד, `IMemoryCache`): כל מופע שומר עותק משלו של הסיכום. משתמש משנה סטטוס דרך מופע 1,
  ומופע 1 מוחק את העותק שלו. הבקשה הבאה מגיעה למופע 2, שעדיין מחזיק את העותק הישן, והמשתמש רואה מספרים
  שלא השתנו עד שהעותק יפוג. בנוסף, כל מופע מחשב את הסיכום בעצמו, כך שהשאילתות הכבדות רצות פעם לכל מופע.
- **עם Redis:** יש עותק אחד, משותף לכל המופעים. מחיקה דרך מופע אחד נראית מיד בכל המופעים, והסיכום מחושב פעם אחת.
  כשמוסיפים מופע שלישי או עשירי, לא צריך לשנות כלום.

Redis הוא גם הבחירה הנפוצה למטמון משותף ב-.NET, עם חבילה רשמית (`Microsoft.Extensions.Caching.StackExchangeRedis`).
‏`HybridCache` מוסיף מעליו הגנה מפני stampede: כשהמטמון ריק ומאה בקשות מגיעות יחד, רק אחת מריצה את השאילתה.

**למה generation ולא מחיקה של המפתח?** חישוב של הסיכום יכול להתחיל לפני שינוי סטטוס ולהסתיים אחריו.
במחיקה רגילה הוא היה כותב את המספרים הישנים בחזרה למטמון, אחרי שהשינוי כבר מחק אותם, והם היו נשארים עד דקה.
עם generation, החישוב הישן נכתב תחת ה-generation הישן, ואף אחד כבר לא קורא אותו. הבדיקה
`Summary_that_finishes_after_an_invalidation_does_not_come_back` משחזרת בדיוק את המצב הזה, ונכשלה על הקוד הקודם.

**למה לכבות את ה-L1 כשיש כמה מופעים?** מחיקה ב-`HybridCache` מנקה את Redis, אבל את העותק שבזיכרון היא מנקה
רק במופע שטיפל בשינוי. המופע השני היה ממשיך להגיש את העותק הישן שלו עד 10 שניות. nginx שולח את בקשת
הסיכום שאחרי העדכון, בסבב, בדיוק למופע השני, ולכן המשתמש היה רואה מספרים שלא זזו. קריאה מ-Redis לוקחת
מילי-שניות בודדות, עדיין הרבה פחות מהשאילתה עצמה. נבדק ידנית: שינוי סטטוס דרך מופע אחד, ושני המופעים
החזירו מיד את הספירה החדשה.

---

## 8. ביצועים

כל המספרים מגיעים מסקריפטים בתיקייה `backend/tools/perf/`, והפלט הגולמי שמור ב-`backend/tools/perf/results/`.

- **`measure.py`** מריץ את ה-SQL המדויק ש-EF Core מייצר, עם הפרמטרים כמו ב-API. הוא מבצע חימום אחד ומחזיר את הטובה מבין 5 הרצות,
  עם `SET STATISTICS IO, TIME` (קריאות לוגיות, CPU וזמן כולל) ועם תוכנית הביצוע בפועל (`SET STATISTICS XML`).
- **`load.py`** מריץ משתמשים במקביל (ברירת מחדל: 20, למשך 20 שניות) דרך nginx ושני מופעי ה-API. כל משתמש נכנס פעם אחת ושולח את הטוקן בכל קריאה.

המדד העיקרי הוא **קריאות לוגיות**: מספר הדפים של 8KB שהשאילתה קראה. הוא לא תלוי בחומרה.
הזמנים נמדדו על SQL Server באמולציית x86, ולכן הם חסם עליון.

### התוצאות

| פעולה | לפני | אחרי |
|---|---|---|
| עמוד ברירת המחדל (החדשות קודם) | ‏2,412 קריאות, 252 ms CPU | **63 קריאות, 2 ms CPU** |
| מיון לפי עדיפות / סטטוס / עדכון / כותרת | ‏2,412 קריאות, 390–560 ms CPU | ‏64–155 קריאות, 4–8 ms CPU |
| סינון סטטוס + עדיפות | ‏2,295 קריאות, 51 ms | ‏486 קריאות, 9 ms |
| חיפוש, ספירת תוצאות | ‏`LIKE`: ‏588 ms CPU | ‏Full-Text: ‏42 ms CPU |
| 20 משתמשים במקביל | ‏14 בקשות בשנייה | **170 בקשות בשנייה**, 0 שגיאות |
| סיכום | ‏76 ms של שאילתות בכל קריאה | 15 ms (חציון) מהמטמון |

### עומס: 20 ו-50 משתמשים במקביל

נמדד אחרי הוספת ההזדהות, כשכל בקשה עוברת דרך nginx, אחד משני מופעי ה-API, ‏SQL Server ו-Redis.
הפלט המלא ב-`backend/tools/perf/results/load-with-login.md`.

| תרחיש | 20 משתמשים: חציון / 95% | 50 משתמשים: חציון / 95% |
|---|---:|---:|
| עמוד ברירת המחדל | ‏147 / 359 ms | ‏376 / 802 ms |
| סינון סטטוס + עדיפות | ‏98 / 230 ms | ‏222 / 634 ms |
| חיפוש Full-Text | ‏276 / 704 ms | ‏807 / 1,524 ms |
| מיון לפי עדיפות | ‏144 / 490 ms | ‏354 / 682 ms |
| סיכום (מהמטמון) | ‏29 / 110 ms | ‏28 / 109 ms |
| **בקשות בשנייה** | **113** | **134** |
| **שגיאות** | **0** | **0** |

**מה רואים כאן:**

- **אין כשלים.** גם 50 משתמשים בבת אחת לא גרמו לשגיאות או לפסקי זמן. כשיש עומס, הבקשות מחכות קצת יותר, ולא נכשלות.
- **המטמון עובד.** הסיכום נשאר סביב 28 ms בכל עומס, כי הוא נקרא מ-Redis ולא מחושב מחדש על 100,000 שורות.
- **צוואר הבקבוק הוא המסד.** מ-20 ל-50 משתמשים התפוקה עלתה רק מ-113 ל-134 בקשות בשנייה, והזמנים עלו:
  ‏SQL Server מגיע לגבול שלו. כאן הוא רץ באמולציית x86, ולכן על שרת Linux רגיל המספרים יהיו טובים יותר.
  החיפוש הוא הבקשה הכבדה ביותר.
- **הצעד הבא בקנה מידה גדול יותר:** עותק קריאה (read replica) של SQL Server לרשימות ולחיפוש, ו-`COUNT` במטמון לכל צירוף
  מסננים (פרק 14). להוסיף עוד מופעי API לא יעזור, כי הם לא צוואר הבקבוק.

### צוואר הבקבוק הראשון: כל עמוד סרק ומיין את כל הטבלה

השאילתה של עמוד ברירת המחדל:

```sql
SELECT … FROM Requests ORDER BY CreatedAt DESC, Id DESC OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
```

תוכנית הביצוע לפני התיקון: `Clustered Index Scan` קרא את כל 100,000 השורות, ו-`Sort` מיין אותן כדי להחזיר 20.
היה אינדקס על `CreatedAt DESC`, אבל SQL Server שומר בו את `Id` בסדר עולה, והשאילתה מבקשת `Id DESC`.
התיקון (המיגרציה `IndexesMatchListOrder`) כתב את המפתח במפורש: `(CreatedAt DESC, Id DESC)`.
אחרי התיקון, התוכנית קוראת את האינדקס בסדר הנכון ועוצרת אחרי 20 שורות (`Top` ← `Index Scan` ← 20 × `Clustered Index Seek`).

### צוואר הבקבוק השני: מיון לפי עמודות אחרות תחת עומס

**התסמין:** גם אחרי התיקון הראשון, בדיקת העומס הראתה 14 בקשות בשנייה.

**הסיבה:** למיון לפי עדיפות, סטטוס, עדכון או כותרת לא היה אינדקס. כל עמוד כזה עלה כ-400 ms CPU,
ועשרים משתמשים כאלה הרוו את המעבד.

**התיקון** (המיגרציה `SortIndexes`): אינדקס צר לכל עמודה שאפשר למיין לפיה. אינדקס על עמודה אחת נשמר כ-`(column, Id)`.
סריקה קדימה נותנת `ASC`, וסריקה אחורה נותנת `DESC`, כך שאינדקס אחד משרת את שני הכיוונים. התפוקה עלתה פי 12.

### המחיר של האינדקסים

| | גודל |
|---|---:|
| הטבלה עצמה (האינדקס המקובץ) | 17.9 MB |
| כל האינדקסים שאינם מקובצים, יחד | 31.3 MB |

כל שינוי סטטוס מתחזק גם את האינדקסים שמכילים את העמודות שהשתנו: 52 קריאות לוגיות לעדכון אחד.
במסך הזה יש הרבה יותר קריאות מכתיבות, ולכן זו פשרה נכונה.

### שחזור המדידות

```bash
docker compose up -d --build
```

```bash
python3 backend/tools/perf/measure.py --plans
```

```bash
python3 backend/tools/perf/load.py --users 20 --seconds 30
```

---

## 9. הקוד צעד אחר צעד: השרת

### `Pniyot.Domain`: הכללים העסקיים

| קובץ | מה הוא עושה |
|---|---|
| `Common/AggregateRoot.cs` | מחלקת בסיס שמחזיקה רשימת אירועי דומיין (`DomainEvents`, ‏`ClearDomainEvents`) |
| `Common/IDomainEvent.cs`, ‏`DomainException.cs` | הממשק לאירוע, וחריגה בסיסית לשגיאות עסקיות |
| `Requests/Request.cs` | הפנייה. אין לה setters ציבוריים: משנים אותה רק דרך `ChangeStatus(target, changedBy, utcNow)`. המתודה בודקת את זרימת העבודה, מעדכנת `Status` ו-`UpdatedAt`, ומוסיפה אירוע `RequestStatusChanged`. הגבולות (`TitleMaxLength` ודומיו) מוגדרים כאן ומשמשים גם את EF וגם את בדיקות הקלט |
| `Requests/RequestStatus.cs`, ‏`RequestPriority.cs` | ה-enums. הערכים מתחילים ב-1, כדי ש-0 יהיה תמיד ערך לא חוקי |
| `Requests/StatusTransitions.cs` | טבלת המעברים המותרים ו-`AllowedFrom(status)`. המקור היחיד לכללים |
| `Requests/InvalidStatusTransitionException.cs` | נזרקת כשמנסים מעבר אסור. השירות הופך אותה ל-422 |
| `Requests/RequestStatusChanged.cs` | האירוע: מזהה, סטטוס קודם, סטטוס חדש, מי ומתי |
| `Requests/RequestStatusChange.cs` | שורת ההיסטוריה. `From(event)` בונה אותה מהאירוע |
| `Requests/RequestStatusNames.cs` | שמות הסטטוסים לתצוגה בהודעות השגיאה |
| `Users/User.cs` | המשתמש: שם משתמש (נשמר באותיות קטנות), שם מלא, ו-hash של הסיסמה. נוצר רק דרך `User.Create` |

### `Pniyot.Application`: מה המערכת עושה

| קובץ | מה הוא עושה |
|---|---|
| `Common/IPniyotDbContext.cs` | ממשק מעל ה-DbContext: שלושת ה-`DbSet`, ‏`SaveChangesAsync` ו-`Entry`. השירותים לא תלויים ב-EF של Infrastructure |
| `Common/ICurrentUser.cs` | "מי המשתמש הנוכחי". מומש ב-Api מתוך הטוקן (`ClaimsCurrentUser`) |
| `Auth/LoginCommand.cs` | גוף הכניסה, התשובה (`LoginResponse`) וה-validator: שם משתמש וסיסמה חובה |
| `Auth/AuthService.cs` | מחפש את המשתמש, בודק את הסיסמה ומבקש טוקן. מחזיר `null` גם למשתמש שלא קיים וגם לסיסמה שגויה |
| `Auth/IPasswordHasher.cs`, ‏`Auth/ITokenService.cs` | הממשקים ל-hash ולטוקן. המימושים ב-Infrastructure וב-Api |
| `Common/PagedResult.cs` | `Items`, ‏`Page`, ‏`PageSize`, ‏`TotalCount` |
| `Requests/RequestDto.cs` | מה שחוזר ללקוח: `RequestDto` לרשימה, ‏`RequestDetailsDto` לפנייה אחת (גם התיאור), ‏`StatusChangeDto` להיסטוריה. ‏`Version` כמספר |
| `Requests/RequestMappings.cs` | המיפוי בין ישות ל-DTO. ‏`ToDtoExpression` משמש בתוך שאילתות, כדי שההטלה תתבצע ב-SQL; ‏`ToDto()` משתמש באותו ביטוי מקומפל אחרי שמירה |
| `Requests/Queries/RequestListQuery.cs` | פרמטרי הרשימה, עם ברירות מחדל: עמוד 1, ‏20 שורות, החדשות קודם |
| `Requests/Queries/RequestListQueryValidator.cs` | ‏`page` בין 1 ל-10,000, ‏`pageSize` בין 1 ל-100, אורכי טקסט, ערכי enum, ותאריך הסיום לא מוקדם מתאריך ההתחלה |
| `Requests/Queries/RequestQueryableExtensions.cs` | ‏`ApplyFilters` ו-`ApplySorting` על `IQueryable`. כל מסנן מתווסף רק אם נשלח. בכל מיון `Id` הוא שובר השוויון |
| `Requests/Queries/IRequestSearch.cs` | אסטרטגיית החיפוש: מקבלת `IQueryable` וטקסט, ומחזירה `IQueryable` מסונן |
| `Requests/Queries/RequestQueryService.cs` | צד הקריאה: `GetPageAsync` (מסננים ← חיפוש ← ספירה ← מיון ← דפדוף ← הטלה ל-DTO, הכול `AsNoTracking`), ‏`GetByIdAsync`, ‏`GetHistoryAsync`, ו-`GetSummaryAsync` שעובר דרך המטמון |
| `Requests/StatusChanges/ChangeStatusCommand.cs` | גופי הבקשות: שינוי בודד ושינוי מרוכז |
| `Requests/StatusChanges/StatusChangeValidators.cs` | בדיקות הקלט: סטטוס מוכר, `expectedVersion` חובה, ובעדכון מרוכז 1–100 פריטים בלי כפילויות |
| `Requests/StatusChanges/StatusChangeResult.cs` | התוצאה: `Updated` / `NotFound` / `Conflict` / `InvalidTransition`, ותוצאת העדכון המרוכז |
| `Requests/StatusChanges/StatusChangeService.cs` | צד הכתיבה. `ApplyAsync` עושה את מה שמתואר בפרק 3. בעדכון המרוכז כל הפניות נטענות בשאילתה אחת, וכל אחת נשמרת בנפרד. אחרי הצלחה המטמון נמחק. הלוגים כוללים מזהים וסטטוסים בלבד |
| `Requests/Summary/RequestSummaryDto.cs` | ‏`Total`, ‏`ByStatus`, ‏`ByPriority`, ‏`TopAssignees`, ‏`GeneratedAt` |
| `Requests/Summary/IRequestSummaryCache.cs` | ‏`GetOrCreateAsync` ו-`InvalidateAsync` |
| `DependencyInjection.cs` | רושם את שלושת השירותים (Scoped) ואת כל ה-validators |

### `Pniyot.Infrastructure`: הקשר לעולם

| קובץ | מה הוא עושה |
|---|---|
| `Persistence/PniyotDbContext.cs` | ה-DbContext. טוען את כל ההגדרות מהאסמבלי, ומחבר `UtcDateTimeConverter` לכל עמודת תאריך |
| `Persistence/Configurations/RequestConfiguration.cs` | הטבלה: אורכים, `tinyint`, `datetime2(3)`, ‏`rowversion` כאסימון מקביליות, אילוצי check, האינדקסים |
| `Persistence/Configurations/RequestStatusChangeConfiguration.cs` | טבלת ההיסטוריה, מפתח זר, האינדקס `(RequestId, ChangedAt)` |
| `Persistence/Configurations/UserConfiguration.cs` | טבלת המשתמשים ואינדקס ייחודי על `UserName` |
| `Persistence/Interceptors/StatusChangeAuditInterceptor.cs` | הופך אירועים לשורות היסטוריה לפני השמירה, ומנקה אותן אם השמירה נכשלה |
| `Persistence/UtcDateTimeConverter.cs` | תאריך שנקרא מהמסד מסומן כ-UTC, כדי שה-JSON יצא עם `Z` |
| `Persistence/DesignTimeDbContextFactory.cs` | מאפשר ל-`dotnet ef` ליצור מיגרציות בלי להריץ את ה-API |
| `Persistence/Migrations/` | חמש מיגרציות: `InitialSchema`, ‏`AddFullTextSearch` (רק אם הרכיב מותקן), ‏`IndexesMatchListOrder` ו-`SortIndexes` (התיקונים מפרק 8), ו-`AddUsersAndDescription` |
| `Security/Pbkdf2PasswordHasher.cs` | ‏hash לסיסמה: PBKDF2-SHA256, ‏100,000 סבבים, salt של 16 בתים. נשמר כ-`סבבים.salt.hash`, כך שאפשר להעלות את מספר הסבבים בלי לשבור סיסמאות קיימות. ההשוואה בזמן קבוע (`FixedTimeEquals`) |
| `Search/FullTextRequestSearch.cs` | הופך את הטקסט לתנאי `CONTAINS` בטוח: עד 8 מילים, רק אותיות וספרות, כל מילה כתחילית (`"perm*" AND "cohen*"`). אופרטורים ומירכאות של המשתמש לא עוברים הלאה |
| `Search/LikeRequestSearch.cs` | גיבוי: `LIKE '%term%'`, עובד על כל SQL Server |
| `Search/SearchOptions.cs` | `Search:Mode`, ‏`FullText` או `Like` |
| `Caching/HybridRequestSummaryCache.cs` | המטמון עם generation, ראו פרק 7 |
| `Caching/RequestSummaryCacheOptions.cs` | ‏`Expiration` (דקה) ו-`LocalExpiration` (10 שניות; ‏0 מכבה את ה-L1) |
| `DependencyInjection.cs` | ‏DbContext עם `EnableRetryOnFailure` והמיירט, ה-hash של הסיסמאות, החיפוש לפי ההגדרות, ‏`HybridCache` ו-Redis, ‏health checks |

### `Pniyot.Api`: הכניסה

| קובץ | מה הוא עושה |
|---|---|
| `Program.cs` | ‏Serilog, רישום השכבות, כותרת `X-Instance`, טיפול בשגיאות, CORS, ‏`UseAuthentication` ו-`UseAuthorization`, ‏OpenAPI ו-Scalar, ה-Controllers, ‏`/health/live` ו-`/health/ready` |
| `ApiServiceCollectionExtensions.cs` | ה-Controllers עם מסנן הבדיקות, enums כמחרוזות ב-JSON, ‏ProblemDetails עם כותרות בעברית, הודעות binding בעברית, ‏CORS, ‏`ICurrentUser`, ואימות JWT |
| `Controllers/AuthController.cs` | ‏`POST /auth/login`: ‏200 עם טוקן, או 401 |
| `Controllers/RequestsController.cs` | שבע נקודות הקצה, כולן עם `[Authorize]`. ה-Controller דק: קורא לשירות, וממפה את התוצאה ל-200/404/409/422 עם ProblemDetails. כל פעולה מקבלת `CancellationToken` ומעבירה אותו הלאה |
| `Infrastructure/FluentValidationFilter.cs` | לפני כל פעולה, מריץ את ה-validator של כל ארגומנט ומחזיר 400 עם שגיאה לכל שדה. גם שגיאות binding (למשל JSON לא תקין) מוחזרות באותו פורמט |
| `Infrastructure/GlobalExceptionHandler.cs` | חריגה לא צפויה: לוג ברמת Error ותשובת 500 עם `traceId`, בלי פרטים פנימיים. ביטול על ידי הלקוח נרשם ב-Debug בלבד |
| `Auth/JwtOptions.cs` | ההגדרות: ‏`Issuer`, ‏`Audience`, ‏`SigningKey` (לפחות 32 תווים, נבדק בעלייה), ‏`ExpiryMinutes` |
| `Auth/JwtTokenService.cs` | יוצר טוקן חתום עם `sub` (שם משתמש) ו-`name` (שם מלא) |
| `Auth/ClaimsCurrentUser.cs` | המשתמש הנוכחי מתוך הטוקן שכבר אומת |
| `OpenApi/BearerSecuritySchemeTransformer.cs` | מוסיף למסמך OpenAPI סכמת Bearer, כדי שאפשר יהיה לשלוח טוקן מ-`/scalar` |

### משכי חיים בהזרקת תלויות

| שירות | משך חיים | למה |
|---|---|---|
| ‏`PniyotDbContext`, ‏`RequestQueryService`, ‏`StatusChangeService`, ‏`AuthService`, ‏`ICurrentUser` | Scoped | שייכים לבקשה אחת. ה-DbContext לא בטוח לשימוש מכמה threads |
| ‏`StatusChangeAuditInterceptor`, ‏`IRequestSearch`, ‏`IRequestSummaryCache`, ‏`IPasswordHasher`, ‏`ITokenService`, ‏`TimeProvider` | Singleton | בלי מצב, או בטוחים לשימוש מכמה threads |
| ‏validators | Scoped | נרשמים דרך FluentValidation |

### `Pniyot.Seeder`: נתוני הבדיקה

- **`TestDataGenerator`** משתמש ב-Bogus עם seed קבוע. הוא יוצר פניות עם תיאור ועם התפלגות מציאותית של סטטוסים ועדיפויות.
  ארבעת משתמשי ההדגמה הם גם חלק מהמטפלים, כך שאחרי הכניסה כל אחד מוצא פניות שמשויכות אליו.
  ההיסטוריה של כל פנייה נבנית רק ממעברים חוקיים, מ-`New` ועד הסטטוס הסופי שלה.
- **`DatabaseSeeder`** מריץ את המיגרציות ויוצר את משתמשי ההדגמה שעוד לא קיימים, עם hash לסיסמה. אם המסד עדיין בהתאוששות (שגיאה 1801), הוא מנסה שוב כל 5 שניות, עד דקה.
  אחר כך הוא טוען את הנתונים ב-`SqlBulkCopy`: 100,000 שורות בכמה שניות. אם כבר יש נתונים, הוא מדלג. `--reset` מוחק וטוען מחדש.

---

## 10. הקוד צעד אחר צעד: הלקוח

### עקרונות

- **Standalone components**, בלי NgModules.
- **Zoneless:** Angular לא עוקב אחרי כל אירוע בדפדפן. המסך מתעדכן כש-signal משתנה. כל הרכיבים `OnPush`.
- **Signals למצב, RxJS לזמן.** RxJS משמש למה שתלוי בזמן: השהיה, ביטול והחלפה של בקשות.
- **הפרדת אחריות:**
  - `RequestsApi` עושה רק HTTP.
  - `RequestsStore` מחזיק את המצב.
  - רכיבי `ui/` מקבלים `input()` ומחזירים `output()`, ולא פונים לשרת.
  - `RequestsPage` מחבר את כל אלה.

### `core/`

| קובץ | מה הוא עושה |
|---|---|
| `app.config.ts` | ‏`HttpClient` עם שני interceptors (הזדהות ושגיאות שרת), עברית (`LOCALE_ID`), מתאם תאריכים, ‏paginator בעברית, ‏Material Symbols |
| `core/api-config.ts` | כתובת הבסיס `/api/v1` |
| `core/auth/auth-service.ts` | ‏`login` שולח את שם המשתמש והסיסמה ושומר את התשובה ב-`localStorage`; ‏`logout`; ‏`isLoggedIn` בודק גם שהטוקן לא פג; ‏`user` הוא השם שמוצג בסרגל |
| `core/auth/auth.interceptor.ts` | מוסיף `Authorization: Bearer` לכל קריאה. בתשובת 401 מנתק את המשתמש ומחזיר למסך הכניסה, עם הכתובת שממנה הגיע |
| `core/auth/auth.guard.ts` | מסך הפניות פתוח רק למשתמש מחובר. אחרת: מעבר ל-`/login?returnUrl=…` |
| `core/http/server-error.interceptor.ts` | בשגיאת רשת או 500 בפעולת כתיבה, מציג הודעה עם `traceId`. בקריאות GET הדף מציג מצב שגיאה משלו, ולכן אין הודעה כפולה |
| `core/http/problem-details.ts` | הופך `HttpErrorResponse` ל-`ApiError` עם `status`, ‏`title`, ‏`detail`, ‏`errors` לכל שדה, והשדות הנוספים (`currentStatus`, ‏`currentVersion`, ‏`allowedStatuses`) |
| `core/notifier.ts` | הודעות קצרות (snackbar) |
| `core/hebrew-paginator-intl.ts`, ‏`hebrew-datepicker-intl.ts` | תרגום רכיבי Material לעברית |

### `features/login/`

**`login-page`** הוא טופס reactive עם שני שדות חובה, כפתור להצגת הסיסמה, והודעת שגיאה מהשרת ("שם המשתמש או הסיסמה שגויים").
בזמן השליחה הכפתור כבוי. אחרי כניסה מוצלחת המשתמש חוזר לכתובת שביקש (`returnUrl`), או למסך הפניות.

### `features/requests/data-access/`

**`request-query.ts`** הוא מצב התצוגה כאובייקט אחד, `RequestQuery`, עם כמה פונקציות:

- `toQueryParams` / `fromQueryParams` שומרות את המצב בכתובת הדף, כך שאפשר לשתף קישור או לרענן בלי לאבד אותו.
  ערכים פגומים בכתובת חוזרים לברירת המחדל.
- `toHttpParams` בונה את פרמטרי ה-API. מסנן עם כמה ערכים נשלח כמפתח שחוזר על עצמו.
- תאריכים נשלחים כגבולות של יום מקומי שלם (`localDayStart`, ‏`localDayEnd`), כדי שבחירה של "7 בדצמבר"
  תכלול את כל היום בשעון ישראל.

**`requests-api.ts`** כולל מתודה אחת לכל נקודת קצה, ואין בו שום לוגיקה.

**`requests-store.ts`** הוא הלב של המסך. השהיית החיפוש וביטול הבקשות הישנות קורים כאן:

```ts
// הטקסט נכנס לשאילתה רק אחרי 300ms בלי הקלדה
toObservable(this.searchText).pipe(debounceTime(300), map(t => t.trim()), distinctUntilChanged())

// כל שינוי בשאילתה שולח בקשה. switchMap מבטל את הקודמת אם היא עוד בדרך
combineLatest([toObservable(this.queryState), toObservable(this.reloadCount)]).pipe(
  tap(() => /* loading: true */),
  switchMap(([query]) => this.api.list(query).pipe(
    map(data => ({ data, loading: false, error: null })),
    catchError(error => of({ data: null, loading: false, error: toApiError(error) })),
  )),
)
```

ה-`catchError` נמצא בתוך ה-`switchMap`. אילו היה בחוץ, שגיאה אחת הייתה סוגרת את הזרם, והחיפוש הבא לא היה נשלח.

עוד ב-store:

- **שינוי סטטוס בתצוגה מסוננת:** `changeStatus` טוען מחדש את העמוד כשהתצוגה מסוננת לפי סטטוס או ממוינת לפי סטטוס או עדכון,
  כי השורה יכולה לצאת מהתצוגה או לזוז בה. אחרת הוא מחליף את השורה במקום.
- **סיכום וזרימת עבודה:** ‏`refreshSummary` טוען את הסיכום. ‏`loadWorkflow` טוען את זרימת העבודה, ו-`canChangeFrom` משתמש בה.

### `features/requests/ui/`

| רכיב | מה הוא עושה |
|---|---|
| `request-filters` | שדה חיפוש, בחירה מרובה של סטטוס ועדיפות, ארגון, מטפל, טווח תאריכים, וכפתור "נקה". מדווח על שינויים כלפי מעלה |
| `request-table` | ‏`mat-table` עם `matSort` ו-`mat-paginator`. מיון ודפדוף לא מופעלים על השורות שכבר נטענו: הם נשלחים כ-`output` ומשם לשרת. לחיצה על שורה (או על הכותרת, גם מהמקלדת) פותחת את חלון הפרטים. יש בו תיבות סימון לבחירה מרובה, ותפריט לכל שורה (שינוי סטטוס, פרטים והיסטוריה). ‏`canChangeStatus` מגיע מזרימת העבודה שבשרת |
| `status-change-dialog` | מציע רק מעברים מותרים. בזמן השמירה אי אפשר לסגור אותו. ב-409 הוא טוען את הגרסה העדכנית ומסביר מה השתנה. ב-422 הוא מציג את המעברים המותרים |
| `request-details-dialog` | כל פרטי הפנייה (כולל התיאור) והיסטוריית הסטטוסים: מתי, מאיזה סטטוס לאיזה, ומי. שתי קריאות במקביל עם `rxResource`, לכל אחת מצב טעינה ושגיאה משלה. כפתור "שינוי סטטוס" פותח את חלון השינוי, ואחריו הפרטים וההיסטוריה נטענים מחדש |
| `bulk-result-dialog` | התוצאה של כל פריט בעדכון מרוכז |
| `summary-cards` | ספירות לפי סטטוס ועדיפות, המטפלים העמוסים, מתי הנתונים חושבו, ושהם מגיעים מהמטמון |
| `status-columns-3d` + ‏`status-columns-scene` | עמודות תלת־ממדיות של הסטטוסים ב-Three.js. נטענות עם `@defer (on idle)` ו-`import()` דינמי, ולכן לא מאטות את הטעינה הראשונה (בערך 111KB דחוס, בחבילה נפרדת). הן מציירות רק בזמן שהעמודות גדלות ואז עוצרות, ומשחררות את המשאבים כשהרכיב נהרס. בלי WebGL הרכיב מוסתר והפסים הרגילים נשארים |

### `features/requests/requests-page.ts`

הרכיב שמחבר הכול:

- **הכתובת:** קורא את `RequestQuery` מהכתובת בכניסה, ומעדכן את הכתובת בכל שינוי (`effect`).
- **ה-store:** מעביר אירועים מהמסננים ומהטבלה ל-store.
- **החלונות:** פותח את החלונות. אחרי שינוי מוצלח הוא מרענן את הסיכום.
- **הבחירה:** הדף מחזיק את הפניות שנבחרו. הטבלה רק מדווחת על לחיצה (`toggleRow`, ‏`togglePage`), והדף מעדכן את הבחירה.
- **עדכון מרוכז:** מסמנים שורות בתיבות הסימון, ומופיע סרגל עם "העברה לסטטוס…". התפריט מראה לכל סטטוס כמה מהפניות
  שנבחרו יכולות לעבור אליו. עד 100 פניות, עם `takeUntilDestroyed`. אם חלק נכשלו, חלון התוצאות מראה מה קרה לכל אחת.
- **מצבי התצוגה:** בוחר מה להציג. בטעינה מוצג פס התקדמות. כשאין תוצאות מוצג `empty-state` עם כפתור לניקוי המסננים. בשגיאה מוצג `error-state` עם כפתור "נסו שוב".

### `shared/`

- **`labels.ts`:** תוויות בעברית לסטטוסים ולעדיפויות, ו-`LabelPipe`.
- **`ui/status-chip.ts`:** תג צבעוני לסטטוס.
- **`ui/empty-state.ts`, ‏`ui/error-state.ts`:** מצבי "אין נתונים" ו"שגיאה".

---

## 11. הקוד צעד אחר צעד: Docker, ‏nginx ו-CI

### `docker-compose.yml`

| שירות | מה הוא | פרטים |
|---|---|---|
| `sqlserver` | ‏SQL Server 2022 עם Full-Text | נבנה מ-`backend/docker/sqlserver/Dockerfile`. הנתונים ב-volume ‏`sqldata`. בדיקת הבריאות עוברת רק כשכל המסדים ONLINE. על Apple Silicon הוא רץ כ-`linux/amd64` |
| `redis` | ‏Redis 7 | בדיקת בריאות: `redis-cli ping` |
| `seeder` | הכלי שטוען נתונים | מחכה ש-`sqlserver` יהיה בריא, מריץ מיגרציות וטעינה, ויוצא |
| `api` | ה-API | ‏`deploy.replicas: 2`. מחכה שה-seeder יסיים בהצלחה ו-Redis יהיה בריא. ה-L1 של המטמון כבוי. לשני המופעים אותו `Jwt__SigningKey` |
| `web` | ‏nginx עם הלקוח | הפורט היחיד שנחשף לדפדפן: 8080 |

מחרוזות החיבור מוגדרות פעם אחת (`x-connection-strings`) ומשותפות. הסיסמה `Dev_Passw0rd!` מיועדת לפיתוח מקומי בלבד.

### האימג'ים

- **`backend/src/Pniyot.Api/Dockerfile`:**
  - בנייה בשני שלבים. קודם מעתיקים רק את קבצי ה-`.csproj` ומריצים `restore`, כך ש-Docker שומר את שכבת החבילות כל עוד התלויות לא השתנו.
  - אחר כך `publish`. האימג' הסופי מבוסס על ASP.NET runtime בלבד, ורץ כמשתמש שאינו root (`$APP_UID`).
- **`backend/tools/Pniyot.Seeder/Dockerfile`:** אותו מבנה.
- **`frontend/Dockerfile`:** ‏`npm ci` ו-`ng build` באימג' Node. אחר כך מעתיקים את `dist/pniyot-web/browser` ל-nginx.

### `frontend/nginx/default.conf`

- **`upstream api`:** מאזן בין שני המופעים.
  - **`zone`** הוא זיכרון משותף לכל ה-workers. בלעדיו, כל worker סופר את הסבב לבד, ובפועל כל הבקשות הגיעו לאותו מופע.
  - **`keepalive`** משאיר חיבורים פתוחים ל-API.
- **`/api/`:** עובר ל-API. ‏`proxy_next_upstream` מנסה את המופע השני אם הראשון לא עונה.
- **`/health`, ‏`/openapi`, ‏`/scalar`:** עוברים ל-API.
- **קבצים סטטיים:** נשמרים במטמון של הדפדפן לשנה, כי שמות הקבצים כוללים hash.
- **`index.html`:** ‏`no-cache`. כל נתיב אחר מחזיר אותו, כדי שהניתוב של Angular יעבוד.

### ‏CI (`.github/workflows/ci.yml`)

בכל push ובכל pull request רצות שלוש משימות:

| משימה | מה היא עושה |
|---|---|
| `backend` | בונה את האימג' של SQL Server, מריץ `dotnet build` עם אזהרות כשגיאות ואת כל בדיקות היחידה והאינטגרציה, ושומר את תוצאות הבדיקות |
| `frontend` | ‏`npm ci`, בדיקת פורמט (Prettier), בדיקות Vitest ובנייה |
| `e2e` | אחרי ששתי הקודמות עברו: מרים את כל המערכת ב-`docker compose`, מחכה ש-`/health/ready` יענה, ומריץ את בדיקות Playwright. הדוח נשמר כ-artifact |
| `images` | אחרי ששתי הקודמות עברו: בונה את האימג'ים של ה-API, ה-Seeder והלקוח. בענף `main` הוא גם מפרסם אותם ב-GitHub Container Registry |

‏Dependabot מעדכן את חבילות NuGet ו-npm ואת ה-Actions.

---

## 12. בדיקות אוטומטיות

104 בדיקות. הדרישה במבחן היא 4 לפחות, ואחת מהן לפחות בדיקת אינטגרציה.

| מה המבחן דורש | הבדיקות שמכסות את זה |
|---|---|
| תרחיש תקין של שליפה, סינון או עדכון | `Filters_sorting_and_paging_return_exactly_the_expected_page`, ‏`Search_matches_word_prefixes_in_title_or_organization`, ‏`Allowed_change_returns_new_version_and_records_who_changed_it` |
| קלט לא תקין | `Invalid_parameters_return_a_validation_problem_for_each_field`, ‏`Page_size_is_capped_by_validation_not_by_loading_everything`, ‏`Unknown_status_value_returns_400`, ‏`More_than_100_items_is_rejected_before_touching_the_database`, ‏`Move_not_allowed_by_the_workflow_returns_422_with_allowed_statuses` |
| התנגשות מקביליות | `Stale_version_returns_409_with_current_state_and_changes_nothing`, ‏`Concurrent_updates_with_the_same_version_let_exactly_one_win`, ‏`Many_users_updating_the_same_request_at_once_produce_one_winner_and_one_audit_row`, ‏`Second_writer_with_an_outdated_rowversion_is_rejected_and_writes_no_audit` |
| אינטגרציה של API ומסד נתונים | כל 21 הבדיקות ב-`Pniyot.IntegrationTests` |

### בדיקות אינטגרציה (21)

כל בדיקה מריצה את ה-API האמיתי בזיכרון (`WebApplicationFactory`), מול SQL Server עם Full-Text בקונטיינר (Testcontainers).
‏`ApiFixture` מפעיל קונטיינר אחד לכל ההרצה וטוען 3,000 פניות עם seed קבוע, כך שהתוצאות צפויות.
‏`CreateClientAs(name)` חותם טוקן לכל שם, כך שבדיקה יכולה לפעול בשם 20 משתמשים שונים בלי ליצור אותם.
הכניסה עם סיסמה אמיתית נבדקת ב-`AuthTests`.

| קובץ | מה נבדק |
|---|---|
| `RequestListTests` | מסננים משולבים, מיון ודפדוף מחזירים בדיוק את העמוד הצפוי; חיפוש לפי תחילית בכותרת ובארגון; 400 עם שגיאה לכל פרמטר; `pageSize` מעל 100 נדחה; ‏`/workflow` מחזיר את הטבלה שהשרת אוכף |
| `StatusChangeTests` | שינוי מותר: גרסה חדשה, `UpdatedAt` מתקדם, היסטוריה עם מי ומתי; גרסה ישנה: 409, ושום דבר לא השתנה; שני עדכונים במקביל: אחד מנצח; 422; ‏404; ‏400 |
| `ConcurrentRequestsTests` | 20 משתמשים על אותה פנייה: מנצח אחד, 19 התנגשויות, שורת היסטוריה אחת, והמסד מסכים עם התשובה. 20 משתמשים על 20 פניות שונות: כולם מצליחים, אין חסימה |
| `DatabaseConcurrencyTests` | שני DbContext קוראים את אותה שורה. השני נכשל במסד עצמו, ולא נשארת שורת היסטוריה |
| `BulkStatusChangeTests` | פריט תקין, פריט שלא קיים, פריט עם גרסה ישנה ומעבר אסור באותה בקשה: כל אחד מקבל את התוצאה שלו; מעל 100 פריטים: ‏400 |
| `SummaryCacheTests` | הסיכום מגיע מהמטמון, ושינוי סטטוס מוחק אותו |
| `AuthTests` | בלי טוקן: 401; סיסמה שגויה: 401; כניסה עם סיסמה נכונה, ושינוי שנרשם בהיסטוריה על שם המשתמש שנכנס; פרטי פנייה כוללים את התיאור |

### בדיקות יחידה (48)

| קובץ | מה נבדק |
|---|---|
| `RequestStatusTests` | כל מעבר בזרימת העבודה, מותר ואסור; האירוע נוצר; `UpdatedAt` מתעדכן |
| `RequestListQueryValidatorTests`, ‏`StatusChangeValidatorTests` | כל כלל בדיקה |
| `FullTextSearchConditionTests` | הקלט הופך לתנאי `CONTAINS` בטוח, גם עם מירכאות, אופרטורים ותווים מיוחדים |
| `RequestSortingTests` | כל שדה מיון בשני הכיוונים, עם `Id` כשובר שוויון |
| `DateFilterTests` | תאריך שהגיע בשעון המקומי של השרת חוזר ל-UTC, ותאריך בלי אזור זמן נחשב UTC |
| `TestDataGeneratorTests` | אותו seed נותן אותם נתונים, וההיסטוריה עקבית עם הסטטוס |
| `SummaryCacheTests` (יחידה) | קריאה שנייה מגיעה מהמטמון; סיכום שהחישוב שלו הסתיים אחרי ביטול לא חוזר למטמון |
| `PasswordHasherTests` | סיסמה נכונה מתאימה ל-hash שלה; סיסמה שגויה לא; אותה סיסמה מקבלת hash שונה בכל פעם; hash פגום אף פעם לא מתאים ולא זורק |

### בדיקות הלקוח (26, ‏Vitest)

| קובץ | מה נבדק |
|---|---|
| `requests-store.spec.ts` | מחכה להפסקה בהקלדה ושולח בקשה אחת; לא מחפש שוב בגלל רווחים; מתעלם מתשובה ישנה (`switchMap`); מצב שגיאה וניסיון חוזר; מבחין בין ריק, טעינה ושגיאה; חוזר לעמוד 1 כשמסנן משתנה |
| `request-query.spec.ts` | הכתובת: הלוך ושוב בלי לאבד מידע, ברירות מחדל לא נכתבות, ערכים פגומים נדחים; פרמטרי ה-API והימים המקומיים |
| `status-change-dialog.spec.ts` | רק מעברים מותרים; אזהרה לפני סטטוס סופי; סגירה בהצלחה; התנהגות ב-409 וב-422 |
| `request-details-dialog.spec.ts` | מציג לאן אפשר להעביר; בסטטוס סופי מסביר למה הכפתור כבוי; כשזרימת העבודה לא נטענה מציג שגיאה ולא רשימה ריקה |
| `status-columns-3d.spec.ts` | בלי WebGL הרכיב מוסתר ולא זורק שגיאה |
| `auth.spec.ts` | אחרי כניסה הטוקן נשלח בכל קריאה; ‏401 מנתק את המשתמש; כמה 401 יחד מעבירים למסך הכניסה פעם אחת; ‏guard שולח משתמש לא מחובר למסך הכניסה; טוקן שפג נחשב כלא מחובר |
| `app.spec.ts` | המעטפת מציגה את שם המוצר, ובלי כניסה אין כפתור יציאה |

### בדיקות קצה-לקצה (7, ‏Playwright)

התיקייה `automation/` היא פרויקט TypeScript נפרד. הבדיקות פותחות דפדפן Chromium אמיתי, נכנסות עם משתמשי ההדגמה,
ועובדות מול המערכת המלאה: nginx, שני מופעי ה-API, ‏SQL Server ו-Redis. זה מעבר למה שהמבחן דורש: הן מוודאות שכל
החלקים עובדים יחד, כמו שמשתמש רואה אותם.

| קובץ | מה נבדק |
|---|---|
| `login.spec.ts` | משתמש לא מחובר מועבר למסך הכניסה; סיסמה שגויה מציגה שגיאה; סיסמה נכונה פותחת את הפניות, ויציאה מסיימת את החיבור |
| `requests.spec.ts` | חיפוש מילה מחזיר רק פניות שהמילה בכותרת או בארגון שלהן; סינון לפי סטטוס מציג רק את הסטטוס הזה |
| `status-change.spec.ts` | שינוי סטטוס מחלון הפרטים מוסיף שורה להיסטוריה, עם שם המשתמש שנכנס |
| `bulk.spec.ts` | העברה של כמה פניות לסטטוס סופי מבקשת אישור, וביטול לא משנה כלום; מעבר עמוד מנקה את הבחירה ומודיע על כך |
| `concurrency.spec.ts` | שני משתמשים בשני דפדפנים פותחים את אותה פנייה. הראשון שומר, והשני מקבל הודעת התנגשות שמסבירה מה השתנה |

הבדיקות משנות נתונים אמיתיים, ולכן הן רצות אחת אחרי השנייה (`workers: 1`), וכל אחת בוחרת פנייה במצב "חדשה" בעצמה.
‏`helpers.ts` מרכז את הכניסה ואת הפעולות שחוזרות. בכישלון נשמרים צילום מסך ו-trace.

### בעיות שהבדיקות והמדידות תפסו

הבדיקות והמדידות לא נכתבו רק כדי לעמוד בדרישה. אלה בעיות אמיתיות שהן מצאו בזמן הפיתוח:

| בעיה | מה תפס אותה | התיקון |
|---|---|---|
| שורת היסטוריה נשארה ממתינה אחרי התנגשות, כי EF לא קורא ל-`SaveChangesFailed` במקרה הזה | בדיקת אינטגרציה של עדכונים במקביל | ניקוי גם ב-`ThrowingConcurrencyException` |
| הרשימה מיינה את כל הטבלה בכל עמוד | תוכנית הביצוע | מפתח `(CreatedAt DESC, Id DESC)`: מ-2,412 ל-63 קריאות |
| ‏nginx שלח הכול לאותו מופע | הכותרת `X-Instance` | ‏`zone` משותף ב-`upstream` |
| הסיכום הראה מספרים ישנים כשהקריאה הגיעה למופע השני | סקירת הקוד ובדיקה ידנית מול שני המופעים | כיבוי ה-L1 כשיש כמה מופעים |
| ה-Seeder נכשל אחרי הפעלה מחדש של SQL Server | הרצה מחדש של ה-stack | ניסיון חוזר על שגיאה 1801 |
| סיכום שהתחיל להיות מחושב לפני שינוי סטטוס נכתב בחזרה למטמון אחרי הביטול, ומספרים ישנים נשארו עד דקה | סקירת קוד, ואז בדיקת יחידה שמשחזרת את המצב | generation למטמון במקום מחיקה (פרק 7) |
| בחלון הפרטים, כשזרימת העבודה לא נטענה, הוצג "אפשר להעביר ל:" בלי אפשרויות | סקירת קוד | הודעת טעינה או שגיאה עם "לנסות שוב" |
| אחרי שינוי סטטוס מחלון הפרטים, סימון של כמה שורות ברצף ספר רק שורה אחת | בדיקה ידנית בדפדפן | הטבלה מדווחת רק "סומנה שורה X", והדף מעדכן את הבחירה מהערך העדכני שלו (`selected.update`) |
| שגיאת מסד באמצע עדכון מרוכז השאירה את הפניות שכבר נשמרו בלי רענון של הסיכום | סקירת קוד | ניקוי המטמון ב-`finally` כשלפחות פנייה אחת נשמרה, והלקוח טוען מחדש את הרשימה אחרי שגיאת שרת |
| סינון התאריכים זז בשעתיים כשה-API רץ בשעון ישראל, כי ASP.NET Core ממיר `Z` לשעון המקומי | סקירת קוד | המרה חזרה ל-UTC לפני הסינון (`AsUtc`) |
| כניסה עם משתמש שלא קיים חזרה מהר יותר מסיסמה שגויה, וכך אפשר היה לגלות אילו שמות משתמש קיימים | סקירת קוד | גם למשתמש שלא קיים מחשבים hash, כך שהזמן זהה |
| כמה פניות עברו בבת אחת לסטטוס סופי בלחיצה אחת, בלי אישור ובלי דרך חזרה | סקירת UX | חלון אישור לפני העברה מרוכזת לסטטוס סופי, ואזהרה בחלון שינוי הסטטוס |

---

## 13. החלטות טכנולוגיות וחלופות

### 1. מקביליות אופטימית עם `rowversion`, והגרסה בגוף הבקשה

| חלופה | למה לא |
|---|---|
| נעילה פסימית (`UPDLOCK`, או עמודת "נעול על ידי") | מחזיקה נעילה כל זמן שהמשתמש חושב, חוסמת אחרים, וצריכה תפוגת נעילה. לא מתאים לממשק ווב |
| ‏`ETag` עם `If-Match` | התשובה הסטנדרטית שלו היא 412, והמבחן מבקש 409. גרסה בגוף הבקשה עובדת גם לכל פריט בעדכון מרוכז |
| הכתיבה האחרונה מנצחת | זה בדיוק ה-Lost Update שהדרישה אוסרת |

### 2. ‏SQL Server Full-Text Search, מאחורי אסטרטגיה

| חלופה | למה לא |
|---|---|
| רק `LIKE '%term%'` | סורק כל שורה בכל הקלדה. נמדד איטי פי 14, ומאט עוד ככל שהטבלה גדלה. נשאר כגיבוי (`Search:Mode=Like`) |
| Elasticsearch | דירוג וחיפוש מקורב טובים יותר, אבל זה מאגר שני שצריך לסנכרן. לא מוצדק בגודל הזה |

### החלטות נוספות

| החלטה | החלופה שנדחתה ולמה |
|---|---|
| ‏SQL Server ולא MongoDB | הנתונים קבועים ויחסיים. ‏`rowversion`, ‏`GROUP BY`, טרנזקציה אחת לשינוי ולהיסטוריה, ותוכניות ביצוע זמינים בלי עבודה נוספת |
| עדכון מרוכז בהצלחה חלקית | הכול-או-כלום זורק 99 שינויים תקינים בגלל אחד (פרק 6) |
| ‏`HybridCache` מעל Redis, לסיכום בלבד | ‏`IMemoryCache` לבד: כל מופע מחזיק עותק משלו. מטמון של כל התשובה: קשה לבטל אותו כשהנתונים משתנים |
| בלי MediatR ובלי repository גנרי | שתי שכבות עקיפין בלי תועלת לשבע נקודות קצה. ‏`DbSet` כבר משמש כ-repository |
| דפדוף לפי היסט (offset) | ‏keyset מהיר יותר בעמודים עמוקים, אבל לא מאפשר "קפיצה לעמוד 37", והטבלה צריכה את זה |
| ‏`mat-table` של Angular Material | רכיב מוכר ונגיש, עם `matSort` ו-`mat-paginator` שמתחברים בקלות למיון ולדפדוף בשרת |
| ‏JWT ולא cookie של session | ‏session בשרת מחייב מצב משותף בין שני המופעים (או sticky sessions). טוקן חתום מאומת בכל מופע לבד |
| ‏PBKDF2 מה-BCL ולא ASP.NET Core Identity | ‏Identity מביא טבלאות, תפקידים, אישור מייל ונעילת חשבון, ואין בהם צורך כאן. ‏`Rfc2898DeriveBytes.Pbkdf2` הוא האלגוריתם ש-Identity עצמו משתמש בו |

### מה הושאר בחוץ בכוונה

| לא נבנה | למה |
|---|---|
| תור הודעות / outbox | אף דרישה לא צורכת אירועים. אירוע הדומיין הוא המקום שבו מחברים את זה כשיהיה צורך |
| מיקרו-שירותים | דומיין אחד וקטן |
| הרשאות לפי תפקיד, ניהול משתמשים, רענון טוקן | כל משתמש מחובר רשאי לשנות כל פנייה. משתמשים נוצרים ב-Seeder |

---

## 14. מגבלות ומה אפשר לשפר

**מגבלה ידועה: עמודים עמוקים איטיים.** בדפדוף לפי היסט, המסד עובר על כל השורות שמדלגים עליהן. עמוד 1 קורא 63 דפים,
ועמוד 2,000 קורא כ-122,000. משתמשים כמעט לא מגיעים לעומק כזה, ו-`page` מוגבל ל-10,000.
**השיפור:** דפדוף keyset (`WHERE (CreatedAt, Id) < (@c, @id)`) ל"הבא" ול"הקודם" ולגלילה אינסופית, ודפדוף לפי היסט רק לקפיצה לעמוד מסוים.

עוד דברים שאפשר לשפר:

- **ספירה בכל עמוד.** `COUNT(*)` רץ בכל החלפת עמוד. אפשר לשמור אותו במטמון לכל צירוף מסננים לכמה שניות.
- **חיפוש לפי מילים בלבד.** החיפוש מוצא מילים ותחיליות של מילים ("perm" מוצא את "permit"), אבל לא כל רצף אותיות ("erm" לא מוצא).
  מעל כמיליון שורות, או כשצריך דירוג, כדאי לעבור למנוע חיפוש.
- **הזדהות.** הטוקן שמור ב-`localStorage`, ולכן קוד זדוני בדף (XSS) יכול לקרוא אותו; cookie עם `HttpOnly` מגן מזה.
  אין הגבלת ניסיונות כניסה (rate limiting) ואין רענון טוקן: אחרי 8 שעות נכנסים שוב.
- **"הפניות שלי".** המסך "מטפל אחד, ממוין לפי עדכון" קורא 1,798 דפים. אם הוא יהפוך למסך הראשי, כדאי להוסיף אינדקס `(AssignedTo, UpdatedAt DESC, Id DESC)`.

---

## 15. תוכנית עבודה

**איך העבודה מחולקת:**

- **אפיקים:** יכולות גדולות.
- **סיפורים:** תוצאה שאפשר לראות או לבדוק. לכל סיפור יש תוצר מצופה, הערכה ותלויות.

ההערכות הן בשעות עבודה מרוכזת. הסקריפט `tools/github/import-work-plan.py` הופך את טבלת הסיפורים ל-GitHub Issues.

### אפיקים

| אפיק | מטרה | סעיפים במבחן | הערכה |
|---|---|---|---:|
| E1 תשתית | ה-solution, הדומיין, הסכמה, 100 אלף רשומות | 6, 10 | 7 שעות |
| E2 API לשליפת פניות | דפדוף, סינון, חיפוש, מיון, סיכומים | 1 | 8 שעות |
| E3 שינויי סטטוס | זרימת עבודה, מקביליות, היסטוריה, עדכון מרוכז | 2, 3, 4 | 9 שעות |
| E4 מטמון | מטמון הסיכום, ביטול, כמה מופעים | 7 | 3 שעות |
| E5 לקוח Angular | מסך הפניות והחלונות | 5 | 14 שעות |
| E6 בדיקות | יחידה, אינטגרציה, מקביליות ולקוח | 8 | 9 שעות |
| E7 ביצועים | מדידה, צוואר בקבוק, תיקון, מדידה חוזרת | 6 | 5 שעות |
| E8 מסירה | ‏Docker, ‏CI, תיעוד | 10, 11 | 12 שעות |
| E9 סקירה ושיפורים | סקירת קוד, תיקונים, מבנה תיקיות, תיעוד מאוחד | 5, 7, 10, 11 | 13 שעות |
| E10 משתמשים ופרטי פנייה | כניסה עם משתמש וסיסמה, חלון פרטים עם תיאור והיסטוריה | 3, 5 | 7 שעות |
| E11 בדיקות קצה-לקצה | ‏Playwright מול המערכת המלאה, ב-CI | 8 | 4 שעות |
| **סך הכול** | | | **91 שעות** |

### סיפורים

| מזהה | אפיק | סיפור | תוצר מצופה | הערכה | תלוי ב- |
|---|---|---|---|---:|---|
| S1 | E1 | solution ריק עם השכבות שהוסכמו, ואזהרות מהדר כשגיאות | ארבעה פרויקטים ושני פרויקטי בדיקה שנבנים בלי אזהרות | 2 שעות | |
| S2 | E1 | הדומיין אוכף את זרימת הסטטוסים ומעלה אירוע בכל שינוי | `Request.ChangeStatus`, ‏`StatusTransitions`, ‏`RequestStatusChanged` ובדיקות יחידה | 2 שעות | S1 |
| S3 | E1 | תכנון הסכמה: טבלאות, אילוצים ואינדקסים, במיגרציות | מיגרציה ראשונה עם `rowversion` ואינדקסים | שעה | S2 |
| S4 | E1 | טעינת 100,000 פניות עקביות עם היסטוריה, דטרמיניסטית, בשניות | ‏`Pniyot.Seeder` עם `--reset` | 2 שעות | S3 |
| S5 | E2 | עמוד אחד של פניות, מסונן לפי סטטוס, עדיפות, ארגון, מטפל ותאריכים | ‏`GET /api/v1/requests` ו-`PagedResult` | 3 שעות | S3 |
| S6 | E2 | מיון לפי שישה שדות, עם דפדוף יציב | ‏`sortBy`, ‏`sortDirection`, ו-`Id` כשובר שוויון | שעה | S5 |
| S7 | E2 | חיפוש מהיר בכותרת ובשם הארגון | ‏`IRequestSearch` עם Full-Text ו-LIKE | 2 שעות | S5 |
| S8 | E2 | ספירות לפי סטטוס ועדיפות, והמטפלים העמוסים | ‏`GET /summary` | שעה | S3 |
| S9 | E2 | קלט שגוי מחזיר 400 ברור לכל שדה, ולכל השגיאות פורמט אחד | ‏validators ו-ProblemDetails | שעה | S5 |
| S10 | E3 | שינוי סטטוס; מעבר אסור מחזיר 422 עם המעברים המותרים | ‏`PATCH /{id}/status` עם 404 ו-422 | 2 שעות | S2 |
| S11 | E3 | שינוי של מישהו אחר מחזיר 409 במקום להידרס | בדיקת גרסה בשירות ובמסד | 3 שעות | S10 |
| S12 | E3 | כל שינוי נרשם (מי, מתי, מ-, אל) באותה טרנזקציה, ואפשר לצפות בו | המיירט ו-`GET /{id}/history` | 2 שעות | S10 |
| S13 | E3 | העברה של עד 100 פניות בבת אחת, עם תוצאה לכל אחת | ‏`POST /status/bulk` | 2 שעות | S11 |
| S14 | E4 | הסיכום במטמון, מתרענן אחרי כל שינוי, ונכון עם שני מופעים | ‏`HybridRequestSummaryCache` על Redis | 3 שעות | S8, S10 |
| S15 | E5 | טבלת הפניות עם דפדוף, מיון וסינון בשרת, והמצב נשמר בכתובת | ‏`mat-table`, מסננים, ‏`request-query.ts` | 5 שעות | S5, S6 |
| S16 | E5 | החיפוש מחכה להפסקה בהקלדה, ולא מציג תוצאות של חיפוש ישן | ‏`debounceTime` ו-`switchMap` ב-store | 2 שעות | S15 |
| S17 | E5 | מצבי טעינה, "אין תוצאות" ושגיאה, עם ניסיון חוזר | ‏`empty-state`, ‏`error-state` | שעה | S15 |
| S18 | E5 | שינוי סטטוס בחלון; בהתנגשות רואים את הגרסה העדכנית ובוחרים שוב | ‏`status-change-dialog` | 3 שעות | S11, S15 |
| S19 | E5 | צפייה בהיסטוריה, והעברה של הרבה פניות בבת אחת | חלון היסטוריה, ‏`bulk-result-dialog` | 2 שעות | S12, S13 |
| S20 | E5 | כרטיסי הסיכום, ומתי הנתונים חושבו | ‏`summary-cards` | שעה | S8, S14 |
| S21 | E6 | בדיקות יחידה | ‏`Pniyot.UnitTests` | 2 שעות | S9, S7 |
| S22 | E6 | בדיקות אינטגרציה מול SQL Server אמיתי | ‏`Pniyot.IntegrationTests` עם Testcontainers | 3 שעות | S13, S14 |
| S23 | E6 | בדיקות מקביליות: שני עדכונים, 20 עדכונים, והתנגשות במסד | ‏`StatusChangeTests`, ‏`ConcurrentRequestsTests`, ‏`DatabaseConcurrencyTests` | 2 שעות | S22 |
| S24 | E6 | בדיקות לקוח: השהיה, ביטול, שגיאה וריק, חלון ההתנגשות | בדיקות Vitest | 2 שעות | S18 |
| S25 | E7 | מדידת השאילתות המרכזיות על 100 אלף שורות ומציאת צוואר הבקבוק | ‏`measure.py`, ‏`results/baseline-before.md` | 2 שעות | S5, S8 |
| S26 | E7 | תיקון צוואר הבקבוק, לפני ואחרי, ומדידה עם משתמשים במקביל | מיגרציות האינדקסים, ‏`load.py`, ‏`results/*-after.md` | 3 שעות | S25 |
| S27 | E8 | ‏`docker compose up` מריץ הכול | ‏`docker-compose.yml` עם בדיקות בריאות ושני מופעים | 3 שעות | S15 |
| S28 | E8 | ה-CI בונה ובודק הכול | ‏`.github/workflows/ci.yml` | 2 שעות | S22, S24 |
| S29 | E8 | תיעוד: הרצה, ארכיטקטורה, החלטות, ביצועים, תוכנית עבודה | המסמך הזה | 3 שעות | הכול |
| S30 | E8 | ממשק והודעות שגיאה בעברית | ממשק מימין לשמאל, הודעות API בעברית | 4 שעות | S29 |
| S31 | E9 | המטמון נכון עם שני מופעים, וכשל ב-Redis לא מפיל שינוי סטטוס | ‏L1 כבוי כשיש כמה מופעים; מחיקה שנכשלת נרשמת בלוג | 2 שעות | S14 |
| S32 | E9 | תיקונים בלקוח: טווח תאריכים לפי יום מקומי, תצוגה מסוננת מתעדכנת, נגישות | ‏`localDayStart/End`, ‏`reload()`, ‏`aria-label` | 3 שעות | S15, S18 |
| S33 | E9 | ה-Seeder עמיד להפעלה מחדש של SQL Server | ניסיון חוזר על שגיאה 1801 | שעה | S4, S27 |
| S34 | E9 | תצוגה תלת־ממדית של הסטטוסים, בלי להאט את הטעינה | ‏`status-columns-3d` עם `@defer` | 3 שעות | S20 |
| S35 | E9 | מבנה `backend/` ו-`frontend/`, ושם הפרויקט Pniyot | הכול בשם החדש; ‏compose, ‏CI ו-Dependabot מעודכנים | 2 שעות | S27, S28 |
| S36 | E9 | מסמך אחד שמסביר הכול | ‏README.md | 2 שעות | הכול |
| S37 | E10 | כל משתמש נכנס עם שם משתמש וסיסמה משלו, וכל שינוי נרשם על שמו | טבלת `Users`, ‏`POST /auth/login`, ‏JWT, מסך כניסה, ‏guard ו-interceptor | 5 שעות | S12, S15 |
| S38 | E10 | לחיצה על פנייה מציגה את כל הפרטים שלה ואת ההיסטוריה | עמודת `Description`, ‏`RequestDetailsDto`, ‏`request-details-dialog` | 2 שעות | S12, S15 |
| S39 | E11 | התהליכים המרכזיים נבדקים בדפדפן אמיתי מול המערכת המלאה | ‏`automation/` עם 9 בדיקות Playwright, ומשימת `e2e` ב-CI | 4 שעות | S37, S38, S27 |

### סדר ותלויות

```mermaid
gantt
    title Pniyot delivery (focused hours)
    dateFormat  X
    axisFormat  %s h
    section Foundation
    E1 Foundation            :e1, 0, 7
    section Backend
    E2 Retrieval API         :e2, after e1, 8
    E3 Status changes        :e3, after e1, 9
    E4 Cache                 :e4, after e3, 3
    section Client
    E5 Angular client        :e5, after e2, 14
    section Quality
    E6 Tests                 :e6, after e4, 9
    E7 Performance           :e7, after e2, 5
    section Delivery
    E8 Docker, CI, docs      :e8, after e6, 12
    E9 Review and polish     :e9, after e8, 13
    E10 Users and details    :e10, after e9, 7
    E11 End-to-end tests     :e11, after e10, 4
```

הנתיב הקריטי הוא E1 ← E3 ← E4 ← E6 ← E8 ← E9 ← E10 ← E11.
‏E5 (הלקוח) ו-E7 (ביצועים) מתחילים ברגע שה-API לשליפה קיים, ועם שני אנשים הם רצים במקביל ל-E3 ול-E4.

### דוגמה לפירוק סיפור למשימות: S11, זיהוי התנגשות

| משימה | הערכה |
|---|---:|
| מיפוי `rowversion` כאסימון מקביליות, וחשיפה שלו כ-`version` | חצי שעה |
| השוואת `expectedVersion` לגרסה שנטענה | חצי שעה |
| תפיסת `DbUpdateConcurrencyException`, טעינה מחדש, ותשובת 409 עם המצב הנוכחי | חצי שעה |
| וידוא ששמירה שנכשלה לא משאירה שורת היסטוריה | חצי שעה |
| בדיקות אינטגרציה: גרסה ישנה, עדכונים במקביל, התנגשות במסד | שעה |

### סיכונים

| סיכון | איך צומצם |
|---|---|
| באגים של מקביליות מופיעים רק תחת עומס אמיתי | הבדיקות שולחות בקשות HTTP אמיתיות במקביל, מול SQL Server אמיתי |
| החיפוש איטי על הרבה נתונים | נמדד מוקדם (S25); ‏Full-Text, עם LIKE כגיבוי |
| הסביבה של הבודקים שונה | הכול רץ ב-Docker, וה-CI מוכיח בנייה נקייה |

---

## 16. מיפוי לדרישות המבחן

| סעיף | איפה במסמך | ההוכחה |
|---|---|---|
| מבנה פנייה ו-100,000 רשומות שאפשר ליצור מחדש | פרקים 4, 9 (Seeder) | ‏`TestDataGeneratorTests`; ‏`--reset` |
| 1. שליפת נתונים: דפדוף, סינון משולב, חיפוש, מיון לפי 6 שדות, 3 Aggregations, הגבלת עמוד, ‏`CancellationToken`, ‏DTOs | פרקים 4, 5, 9 | ‏`RequestListTests` |
| תיעוד: איך נמנעת טעינה לזיכרון ואיך האינדקסים עוזרים | פרק 4 | |
| 2. ‏404, ‏400/422, ‏409, ‏`UpdatedAt` ו-`RowVersion`, בלי Lost Update | פרק 6 | ‏`StatusChangeTests`, ‏`ConcurrentRequestsTests`, ‏`DatabaseConcurrencyTests` |
| 3. היסטוריה ונקודת קצה לצפייה בה | פרקים 5, 6, 10 (`request-details-dialog`) | ‏`Allowed_change_returns_new_version_and_records_who_changed_it`, ‏`Signed_in_user_is_recorded_in_the_history` |
| 4. עדכון מרוכז של עד 100, הצלחה חלקית ונימוק | פרק 6 | ‏`BulkStatusChangeTests` |
| 5. ‏Angular: בשרת, השהיה, ביטול, טעינה/ריק/שגיאה, 409, סיכומים, היסטוריה, הפרדת אחריות | פרק 10 | ‏`requests-store.spec.ts`, ‏`status-change-dialog.spec.ts` |
| 6. ביצועים: תוכניות ביצוע, אינדקסים ולמה, צוואר בקבוק והצעה | פרק 8 | ‏`backend/tools/perf/results/` |
| 7. מטמון: תפוגה, ביטול, נימוק, כמה מופעים | פרק 7 | ‏`SummaryCacheTests` |
| 8. בדיקות אוטומטיות | פרק 12 | ‏CI |
| 9. תוכנית עבודה | פרק 15 | |
| 10. איכות קוד | פרקים 3, 9, 10 | אזהרות מהדר כשגיאות, Prettier ב-CI |
| 11. תיעוד: הרצה, גרסאות, מבנה, מסד ואינדקסים, מקביליות ועדכון מרוכז, מטמון, שתי החלטות, מגבלה ושיפור | פרקים 1, 2, 3, 4, 6, 7, 13, 14 | |

---
