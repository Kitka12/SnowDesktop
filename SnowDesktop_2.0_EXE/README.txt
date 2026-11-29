SnowDesktop 2.0 - wydanie bez terminala (Windows 10/11, 64-bit)

1. Zamknij poprzedni SnowDesktop przez ikone obok zegara.
2. Rozpakuj caly ZIP do folderu, np. na Pulpit.
3. Kliknij dwukrotnie Utworz_SnowDesktop.exe. Ten maly program graficzny
   kompiluje SnowDesktop.cs przy pomocy kompilatora .NET Framework z Windows.
   Nie otwiera okna konsoli. Po sukcesie uruchamia efekt.
4. W folderze powstanie SnowDesktop.exe. Od teraz uruchamiaj wylacznie ten plik.
   Mozesz przeniesc go samodzielnie do dowolnego folderu. Nie wymaga pliku .cs,
   PowerShella ani kompilatora przy kolejnych uruchomieniach. Wymaga .NET Framework 4.x.
5. Prawy przycisk na ikonie obok zegara pozwala zmienic ustawienia i wylaczyc program.

Zachowano kod SnowDesktop 2.0 z fizyka sniegu, ukrywaniem przy maksymalizacji
oraz plynniejsza animacja. Zmieniono jedynie punkt wejscia na Main.
W razie bledu sprawdz plik Kompilacja.log. Nie uruchamiaj kompilacji, gdy
poprzedni SnowDesktop.exe nadal dziala. Nie potrzeba administratora ani internetu.
Kompilator graficzny nie jest podpisany cyfrowo; Windows moze pokazac ostrzezenie.
Kod kompilatora jest dolaczony dla przejrzystosci. Narzedzie zostalo zbudowane
na Linuksie jako PE x64; nie zostalo uruchomione na Windows. Wlasciwa aplikacja
C# bedzie kompilowana na Twoim komputerze, nie byla kompilowana tutaj.
