# ליטוש 1.1.0 – ראיות

## לפני ואחרי
התיקייה `after/` מכילה זוגות: משמאל גרסה 1.0.0, מימין גרסה 1.1.0. המספר בשם הקובץ הוא מספר הממצא.

| ממצא | קריירה | הרכבה חופשית |
|---|---|---|
| 1. חשוך מדי | `1_dark_career.jpg` | `1_dark_free.jpg` |
| 2. טקסט וכפתורים חופפים | `2_overlap_career.jpg` | `2_overlap_free.jpg` |
| 3. טקסט שלא מוצג נכון | `3_text_career.jpg` | `3_text_free.jpg` |
| 4. הבהוב בתפריט | `4_flicker_menu.jpg`, והמדידות ב-`flicker/` | התפריט משותף לשני המצבים |
| 5. מלאי וחנות | `5_inventory_career.jpg`, `5_shop_career.jpg` | `5_inventory_free.jpg` |
| 6. תחושה | `6_feel_career.jpg` | `6_feel_free.jpg` |
| 7. פנל הצד והברגים | `7_panel_career.jpg` | `7_panel_free.jpg` |
| 8. הרכבה צעד אחר צעד | `8_assembly_career.jpg`, `8_assembly_laptop.jpg`, `8_assembly_console.jpg`, `8_assembly_phone.jpg` | `8_assembly_free.jpg` |

## מדידות
- `flicker/` – הבהוב בתפריט לפני ואחרי (60 שניות, כל פריים).
- `perf_linux.txt` – קצב פריימים ברינדור פנימי של 2560x1440.

## מגבלה
המסך במחשב הבדיקה הוא 1920x1080. רזולוציות גדולות ממנו נבדקו בחלון הגדול ביותר עם אותו יחס מסך (הפריסה תלויה רק ביחס), והביצועים ב-1440p נמדדו ברינדור פנימי בגודל הזה.
