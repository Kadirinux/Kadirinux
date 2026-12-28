# Bölüm 12: Nasreddin Hoca - Tavşanın suyunun suyu. N=Kerem, A=yabancı misafir, H=Hoca
HOOK = "Çorba diye SU verdi!"
BEATS = [
 ("b01", "N", "Hoca, misafirine çorba diye sıcak su vermiş! Ama bir dinleyin, haklı.", 0.7),
 ("b02", "N", "Bir gün bir köylü, Nasreddin Hoca'ya koca bir tavşan getirmiş. Hoca tavşanı pişirmiş, adamı güzelce ağırlamış.", 0),
 ("b03", "N", "Bir hafta sonra kapı çalmış. Gelen, bir yabancı.", 0),
 ("b04", "A", "Hocam, ben sana tavşan getiren köylünün komşusuyum!", 0),
 ("b05", "H", "Hoş geldin, buyur otur. Tavşanın suyuna çorba yaptık, afiyet olsun.", 0),
 ("b06", "N", "Ertesi hafta kapı yine çalmış. Bu sefer başka bir yabancı.", 0),
 ("b07", "A", "Hocam, ben de o köylünün komşusunun komşusuyum!", 1.0),
 ("b08", "H", "Maşallah! Tavşan küçüktü ama komşusu pek çokmuş. Otur bakalım.", 1.2),
 ("b09", "N", "Hoca mutfağa gitmiş, bir tas sıcak su getirip adamın önüne koymuş.", 0),
 ("b10", "A", "Hocam, bu ne? Bu bildiğimiz sıcak su!", 0),
 ("b11", "H", "Olur mu canım! Sen, komşunun komşususun. Bu da, tavşanın suyunun suyu!", 2.6),
 ("b12", "N", "Herkese, yakınlığı kadar çorba.", 3.9),
]
# Yönetim: x=sahnedeki yer (kısa liste: yürüyüş), hat, mic=mikrofonu tutan el (R/L), g=boş elin jestleri, prop, shots, m=yüz/duruş
LOOK = {"spot": 0xffe6c4, "rimL": 0x6d8cff, "rimR": 0xff4f9a}
DIR = {
 "b01": dict(x=[0, 0], mic="R", g=["open", "point", "shrug"], shots=["closeC", "medL"], m=dict(by=.05, lean=.10)),
 "b02": dict(x=[-.5, .5], mic="R", g=["open", "offer", "offer", "open2", "chest"], prop="rabbit", shots=["wide", "medR", "closeL"], m=dict(by=.02)),
 "b03": dict(x=[.5, .95], mic="L", swap=True, g=["open2", "knock", "stool"], shots=["medC", "wideL"], m=dict(by=.03)),
 "b04": dict(x=[-.4], hat="kasket", mic="L", g=["chest", "open", "point"], shots=["closeR"], m=dict(yaw=.42, hp=-.10, hr=.12, by=.05, gz=.5)),
 "b05": dict(x=[.4], hat="kavuk", mic="R", g=["open", "open2", "chest"], shots=["closeL", "medL"], m=dict(yaw=-.36, hp=.04, hr=-.08, bt=-.1, lid=.22, gz=-.5)),
 "b06": dict(x=[.3, -.3], mic="R", g=["open2", "knock", "shrug"], shots=["wideR", "medC"], m=dict(by=.05)),
 "b07": dict(x=[-.4], hat="bere", mic="L", g=["open", "chest", "far"], shots=["closeR"], m=dict(yaw=.42, hp=-.12, hr=-.14, by=.07, gz=.5)),
 "b08": dict(x=[.4], hat="kavuk", mic="R", g=["chin", "small", "open2", "point"], shots=["closeL", "medL"], m=dict(yaw=-.36, hp=.06, hr=.10, bt=.5, lid=.36, gz=-.5)),
 "b09": dict(x=[-.7, .3], mic="R", g=["offer", "offer", "offer2"], prop="bowl", shots=["wide", "medR"], m=dict(by=.03)),
 "b10": dict(x=[-.4], hat="bere", mic="L", g=["offer", "offer", "offer"], prop="bowl", shots=["closeB"], m=dict(yaw=.32, hp=.12, hr=.10, by=.08, gz=.3)),
 "b11": dict(x=[.4], hat="kavuk", mic="R", g=["open", "far", "point", "open", "up"], shots=["medL", "closeL", "closeP"], m=dict(yaw=-.26, hp=.02, hr=-.08, bt=.25, lid=.18, gz=-.35, lean=.10)),
 "b12": dict(x=[0, 0], mic="R", g=["shrug", "open"], shots=["closeC"], m=dict(by=.05, bt=.1)),
}
