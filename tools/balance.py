#!/usr/bin/env python3
"""Turns a career bot report (tools/test_linux.sh -bot N -botfast) into the tables of BALANCE.md.
Usage: tools/balance.py verification/bot/report.txt > /tmp/tables.md"""
import re, sys, collections
days, jobs, bought = [], collections.defaultdict(list), []
for l in open(sys.argv[1], encoding="utf-8"):
    m = re.match(r"DAY (\d+) money (\d+) level (\d+) xp (\d+) income (\d+) expense (\d+) jobs (\d+)", l)
    if m: days.append(tuple(map(int, m.groups())))
    m = re.match(r"JOB (\S+) cat (\S+) day (\d+) lvl (\d+) stars (\d) pay (\d+) steps (\d+)", l)
    if m: jobs[m.group(1)].append((int(m.group(7)), int(m.group(6)), int(m.group(5)), int(m.group(3))))
    m = re.match(r"BOT bought (\S+)", l)
    if m: bought.append((m.group(1), days[-1][0] if days else 1))
print("| בוקר של יום | כסף בקופה | רמה | הכנסות אתמול | הוצאות אתמול | רווח אתמול | עבודות עד כה |\n|---|---|---|---|---|---|---|")
for d, money, lvl, xp, inc, exp, n in days[:20]:
    print(f"| {d} | ₪{money:,} | {lvl} | ₪{inc:,} | ₪{exp:,} | ₪{inc - exp:,} | {n} |")
print("\nשדרוגים שהבוט קנה (יום הקנייה): " + ", ".join(f"{u} ({d})" for u, d in bought))
print("\n| סוג עבודה | הופעות | צעדים בממוצע | תשלום ממוצע | ₪ לצעד | כוכבים |\n|---|---|---|---|---|---|")
for k, v in sorted(jobs.items()):
    n = len(v); s = sum(x[0] for x in v) / n; p = sum(x[1] for x in v) / n
    print(f"| {k} | {n} | {s:.0f} | ₪{p:,.0f} | {p / max(s, 1):.1f} | {sum(x[2] for x in v) / n:.1f} |")
