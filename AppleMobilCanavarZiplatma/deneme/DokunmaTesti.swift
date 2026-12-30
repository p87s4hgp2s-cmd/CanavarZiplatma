import XCTest

/// Deneme sürümünü simülatörde gerçek dokunuşlarla kullanır.
final class DokunmaTesti: XCTestCase {
    let app = XCUIApplication(bundleIdentifier: "com.canavarziplatma.oyun")
    let isim = "Çağrı"

    override func setUp() {
        continueAfterFailure = false
        XCUIDevice.shared.orientation = .landscapeLeft
        app.launchEnvironment["DENEME_KIPI"] = "dokunma"
    }

    // Sıra: durum; dokunuşla zıplama sayısı; kayıt sayısı; ilk isim; ölçek; x; y
    func bilgi() -> [String] {
        let e = app.descendants(matching: .any).matching(identifier: "oyun").firstMatch
        XCTAssertTrue(e.waitForExistence(timeout: 60), "oyun ekranı bulunamadı")
        return ((e.value as? String) ?? "").components(separatedBy: ";")
    }

    func bekle(_ ne: String, _ sure: TimeInterval = 15, _ kosul: ([String]) -> Bool) {
        let son = Date().addingTimeInterval(sure)
        var b = bilgi()
        while !(b.count == 7 && kosul(b)) {
            if Date() > son { XCTFail("\(ne) olmadı, durum: \(b)"); return }
            usleep(200_000)
            b = bilgi()
        }
        print("DOKUNMA-TAMAM \(ne)")
    }

    /// Oyunun 1100x500'lük alanındaki noktaya dokunur.
    func dokun(_ x: Double, _ y: Double) {
        let b = bilgi()
        guard b.count == 7, let oran = Double(b[4]), let sol = Double(b[5]), let ust = Double(b[6]) else { XCTFail("ölçek okunamadı"); return }
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: sol + x * oran, dy: ust + y * oran)).tap()
    }

    func goruntu(_ ad: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot())
        a.name = ad
        a.lifetime = .keepAlways
        add(a)
    }

    func testDokunma() {
        app.launch()
        bekle("ana ekran", 60) { $0[0] == "Baslangic" }
        let ilkKayit = Int(bilgi()[2]) ?? 0

        let kutu = app.textFields.firstMatch
        XCTAssertTrue(kutu.waitForExistence(timeout: 20), "isim kutusu yok")
        kutu.tap()
        kutu.typeText(isim)
        goruntu("d1-klavye")
        kutu.typeText("\n")
        XCTAssertEqual(kutu.value as? String, isim)
        print("DOKUNMA-TAMAM isim yazma")
        sleep(1)

        dokun(432, 345) // BAŞLA
        bekle("başla") { $0[0] == "Oynuyor" }
        for _ in 0..<8 where bilgi()[1] == "0" { dokun(600, 250) }
        bekle("dokunuşla zıplama") { $0[1] != "0" }
        dokun(1035, 50) // mola
        bekle("mola") { $0[0] == "Durakladi" }
        goruntu("d2-mola")
        dokun(410, 226) // devam
        bekle("devam") { $0[0] == "Oynuyor" }

        XCUIDevice.shared.press(.home)
        sleep(3)
        app.activate()
        bekle("uygulamadan çıkıp dönünce mola", 30) { $0[0] == "Durakladi" }
        dokun(690, 226) // moladan ana ekrana
        bekle("ana ekrana dönüş ve kayıt") { $0[0] == "Baslangic" && Int($0[2]) == min(10, ilkKayit + 1) }

        dokun(432, 345)
        bekle("ikinci oyun") { $0[0] == "Oynuyor" }
        sleep(2)
        XCUIDevice.shared.press(.home)
        sleep(3)
        app.terminate()
        app.launch()
        bekle("kapatılan oyunun puanı kaybolmaz", 60) { $0[0] == "Baslangic" && Int($0[2]) == min(10, ilkKayit + 2) }
        goruntu("d3-yeniden-acilis")
    }
}
