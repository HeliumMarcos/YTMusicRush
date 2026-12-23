fn main() {
    winres::WindowsResource::new()
        .set_icon("../distribution/assets/icon.ico")
        .set("ProductName", "YTMusicRush")
        .set("FileDescription", "YTMusicRush")
        .compile()
        .unwrap();
}
