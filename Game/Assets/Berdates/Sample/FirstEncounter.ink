VAR visited_bank = false
VAR saw_sunset = false
VAR told_companion = false

-> evening

=== evening ===
Ярино, пам’ятаєш ту лавку під вербою? Я ж казала, що звідти найкраще видно, як сідає сонце. Ти встигла? # id:bank.question # speaker:Лада
* {saw_sunset} [Так. Я ще хвилин десять сиділа, поки з води не зникла остання смужка світла. # id:share_sunset] -> sunset
* {visited_bank && not saw_sunset} [Я була там в обід. На спинці лавки хтось вирізав крихітний човник. Бачила? # id:mention_visit] -> visit
* [А чому ти обрала саме ту лавку? Що ти звідти малюєш? # id:ask_sketch] -> sketch

=== sunset ===
Я теж завжди чекаю, поки вона зникне. Тільки зазвичай мені нікому про це сказати. # id:sunset.reaction # speaker:Лада
-> follow_up

=== visit ===
Ага. Йому щоразу хтось домальовує вітрило крейдою. Після дощу я ходжу дивитися, якого воно тепер кольору. # id:visit.reaction # speaker:Лада
-> follow_up

=== sketch ===
Тільки звідти видно всю вербу. Поки малювала, під нею змінилося сім пар взуття. Дерево вийшло так собі, а кеди гарні. # id:sketch.reaction # speaker:Лада
-> follow_up

=== follow_up ===
{
    - told_companion:
        Я все думаю про ті десять хвилин після заходу сонця. Може, завтра посидимо там удвох? Я візьму термос. # id:sunset.message # speaker:Лада # message
    - visit > 0:
        Ти завтра вільна? Я знайшла вдома коробку кольорової крейди. # id:visit.message # speaker:Лада # message
    - else:
        Знайшла той малюнок. Уявляєш, на краю сторінки твої кеди. Ми тоді ще навіть не були знайомі. # id:sketch.message # speaker:Лада # message
}
-> END
