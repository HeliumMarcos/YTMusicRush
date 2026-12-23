use super::*;
use egui::{
    Align, Button, Color32 as Color, Frame, Label, Layout, RichText as Text, ScrollArea, Stroke,
    Ui, vec2,
};
use ytmusicrush::VERSION;
const BLUE: Color = Color::from_rgb(0, 120, 207);
fn primary(ui: &mut Ui, label: &str) -> bool {
    ui.add(
        Button::new(Text::new(label).strong().color(Color::WHITE))
            .fill(BLUE)
            .min_size(vec2(0., 30.)),
    )
    .clicked()
}
fn panel(ui: &Ui) -> Frame {
    Frame::new()
        .inner_margin(12)
        .corner_radius(16)
        .fill(ui.visuals().faint_bg_color)
        .stroke(Stroke::new(
            1_f32,
            ui.visuals().widgets.noninteractive.bg_stroke.color,
        ))
}
fn clipboard() -> String {
    arboard::Clipboard::new()
        .and_then(|mut c| c.get_text())
        .unwrap_or_default()
        .trim()
        .to_owned()
}
fn folder(path: &std::path::Path) {
    if path.is_absolute() && std::fs::create_dir_all(path).is_ok() {
        let _ = open::that_detached(path);
    }
}
fn quality(s: &store::Settings) -> String {
    if s.audio_format != "mp3" {
        format!("{} original", s.audio_format.to_uppercase())
    } else if s.best_quality {
        "MP3 • VBR".into()
    } else {
        format!("MP3 • {} kbps", s.quality)
    }
}
fn pick(ui: &mut Ui, key: &str, n: &mut usize, options: &[&str]) {
    egui::ComboBox::from_id_salt(key)
        .width(if key == "filter" { 194. } else { 145. })
        .selected_text(options[*n])
        .show_ui(ui, |ui| {
            for (i, &s) in options.iter().enumerate() {
                ui.selectable_value(n, i, s);
            }
        });
}
impl App {
    fn theme(&self, ctx: &egui::Context) {
        let dark = match self.db.settings.theme.as_str() {
            "light" => false,
            "system" => ctx.system_theme() != Some(egui::Theme::Light),
            _ => true,
        };
        ctx.style_mut(|s| {
            let mut v = if dark {
                egui::Visuals::dark()
            } else {
                egui::Visuals::light()
            };
            let rgb = Color::from_rgb;
            v.error_fg_color = if dark {
                rgb(255, 146, 146)
            } else {
                rgb(189, 45, 54)
            };
            v.panel_fill = if dark {
                rgb(14, 17, 21)
            } else {
                rgb(244, 247, 250)
            };
            v.faint_bg_color = if dark { rgb(24, 29, 36) } else { Color::WHITE };
            v.window_fill = v.faint_bg_color;
            v.extreme_bg_color = if dark {
                rgb(17, 22, 28)
            } else {
                rgb(247, 250, 253)
            };
            v.widgets.noninteractive.fg_stroke.color = if dark {
                rgb(162, 174, 188)
            } else {
                rgb(82, 101, 122)
            };
            v.widgets.noninteractive.bg_stroke = Stroke::new(
                1_f32,
                if dark {
                    rgb(41, 52, 66)
                } else {
                    rgb(216, 226, 236)
                },
            );
            let b = &mut v.widgets.inactive;
            b.weak_bg_fill = if dark {
                rgb(32, 43, 55)
            } else {
                rgb(237, 243, 250)
            };
            b.bg_fill = b.weak_bg_fill;
            b.fg_stroke.color = if dark {
                rgb(245, 245, 247)
            } else {
                rgb(32, 43, 56)
            };
            b.bg_stroke = Stroke::new(
                1_f32,
                if dark {
                    rgb(64, 83, 103)
                } else {
                    rgb(178, 196, 216)
                },
            );
            for w in [
                &mut v.widgets.inactive,
                &mut v.widgets.active,
                &mut v.widgets.hovered,
            ] {
                w.corner_radius = 7.into()
            }
            v.widgets.hovered.weak_bg_fill = BLUE;
            v.widgets.hovered.fg_stroke.color = Color::WHITE;
            v.selection.bg_fill = BLUE;
            v.window_corner_radius = 14.into();
            s.visuals = v;
            s.spacing.item_spacing = vec2(8., 8.);
            s.spacing.button_padding = vec2(9., 6.);
            s.text_styles
                .get_mut(&egui::TextStyle::Button)
                .unwrap()
                .size = 11.5;
            s.text_styles.get_mut(&egui::TextStyle::Small).unwrap().size = 10.5;
            s.text_styles.get_mut(&egui::TextStyle::Body).unwrap().size = 12.;
            s.visuals.widgets.active.fg_stroke.color = if dark {
                rgb(245, 245, 247)
            } else {
                rgb(32, 43, 56)
            };
            s.spacing.interact_size.y = 27.;
        });
    }
    pub fn render(&mut self, ctx: &egui::Context) {
        self.theme(ctx);
        egui::CentralPanel::default()
            .frame(
                Frame::new()
                    .fill(ctx.style().visuals.panel_fill)
                    .inner_margin(egui::Margin::symmetric(16, 9)),
            )
            .show(ctx, |ui| self.content(ctx, ui));
        self.modal(ctx)
    }
    fn content(&mut self, ctx: &egui::Context, ui: &mut Ui) {
        let wide = ui.available_width() > 900.;
        let compact = ui.available_height() < 665.;
        let full = ui.available_width();
        let header = if wide { 24. } else { 0. };
        let inset = ((full - 1060.) / 2.).max(header).min(127.);
        let dark = ui.visuals().dark_mode;
        let blue = if dark {
            Color::from_rgb(114, 198, 255)
        } else {
            Color::from_rgb(0, 101, 184)
        };
        ui.horizontal(|ui| {
            ui.add_space(header);
            ui.add(
                egui::Image::new(egui::include_image!("../../distribution/assets/icon.png"))
                    .fit_to_exact_size(vec2(42., 42.)),
            );
            ui.vertical(|ui| {
                ui.spacing_mut().item_spacing.y = 1.;
                ui.horizontal(|ui| {
                    ui.spacing_mut().item_spacing.x = 0.;
                    ui.label(bold("YTMusic", 24.));
                    ui.label(bold("Rush", 24.).color(blue));
                });
                ui.small("Suas músicas favoritas, sempre com você.");
                if wide && !compact {
                    ui.small("Um link. Um MP3. Mil motivos para dar play.");
                }
            });
            ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                ui.add_space(header);
                if ui
                    .add_sized(
                        [135., 35.],
                        Button::new(bold("\u{e9e9}   Configurações", 12.)),
                    )
                    .clicked()
                {
                    self.dialog = Some(Dialog::Settings)
                }
                if ui
                    .add(
                        Button::new(
                            Text::new(if dark { "\u{e706}" } else { "\u{e708}" }).size(22.),
                        )
                        .frame(false),
                    )
                    .on_hover_text("Alternar tema")
                    .clicked()
                {
                    self.db.settings.theme = if dark { "light" } else { "dark" }.into();
                    self.dirty = true
                }
                if let Some(r) = &self.release
                    && ui.button(format!("Atualizar • {}", r.version)).clicked()
                {
                    self.dialog = Some(Dialog::Update(r.clone()))
                }
            });
        });
        if !wide && !compact {
            ui.add_space(12.)
        }
        ui.separator();
        let body_height = ui.available_height() - 50.;
        let body = |ui: &mut Ui| {
            ui.set_height(body_height);
            ui.set_width(full - 2. * inset.min(127.));
            let stack = ui.available_width() < 760. && !compact && body_height > 680.;
            if !compact {
                ui.add_space(8.)
            }
            if !compact {
                ui.horizontal(|ui| {
                    ui.small("♫   Som de qualidade     ·     \u{e73e}   Salvo no seu computador");
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        ui.small("♫   Feito para ouvir de novo");
                    });
                });
            }
            let card = |ui: &mut Ui| {
                ui.set_width(ui.available_width());
                ui.horizontal(|ui| {
                    cloud(ui, blue);
                    ui.vertical(|ui| {
                        ui.spacing_mut().item_spacing.y = 3.;
                        ui.label(bold("O próximo play começa com um link.", 16.));
                        ui.small("Cole o link do YouTube ou arraste e solte aqui.");
                    });
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add_enabled(!self.url.trim().is_empty(), Button::new("Prévia"))
                            .clicked()
                        {
                            if let Some(l) = parse(&self.url) {
                                self.analyze(ctx, l)
                            } else {
                                self.notice = "Link inválido.".into()
                            }
                        }
                        if !self.db.settings.profiles.is_empty() {
                            ui.menu_button("Perfis", |ui| {
                                for profile in self.db.settings.profiles.clone() {
                                    if ui
                                        .button(profile["name"].as_str().unwrap_or("Perfil"))
                                        .clicked()
                                    {
                                        let mut current = json!(self.db.settings);
                                        for k in [
                                            "destination",
                                            "audioFormat",
                                            "quality",
                                            "bestQuality",
                                            "embedCover",
                                            "numberTracks",
                                            "namingPattern",
                                        ] {
                                            if !profile[k].is_null() {
                                                current[k] = profile[k].clone()
                                            }
                                        }
                                        if let Ok(s) =
                                            serde_json::from_value::<store::Settings>(current)
                                            && s.destination.is_absolute()
                                        {
                                            self.db.settings = s;
                                            self.dirty = true
                                        }
                                        ui.close_menu()
                                    }
                                }
                            });
                        }
                    });
                });
                if !compact {
                    ui.add_space(7.)
                }
                let mut send = std::mem::take(&mut self.pasted) && self.db.settings.auto_paste;
                ui.allocate_ui_with_layout(
                    vec2(ui.available_width(), 28.),
                    if stack {
                        Layout::top_down(Align::Min)
                    } else {
                        Layout::left_to_right(Align::Center)
                    },
                    |ui| {
                        let bw = if stack {
                            ui.available_width()
                        } else if wide {
                            178.
                        } else {
                            132.
                        };
                        let h = if compact { 40. } else { 49. };
                        let input_width = if stack {
                            bw
                        } else {
                            ui.available_width() - bw - 10.
                        };
                        Frame::new()
                            .corner_radius(12)
                            .inner_margin(egui::Margin::symmetric(10, 4))
                            .fill(ui.visuals().extreme_bg_color)
                            .stroke(ui.visuals().widgets.inactive.bg_stroke)
                            .show(ui, |ui| {
                                ui.set_width(input_width - 22.);
                                ui.set_height(h - 10.);
                                ui.horizontal_centered(|ui| {
                                    let edit = ui.add(
                                        egui::TextEdit::singleline(&mut self.url)
                                            .desired_width(ui.available_width() - 105.)
                                            .hint_text("Cole seu link do YouTube aqui…")
                                            .font(egui::FontId::proportional(13.))
                                            .frame(false),
                                    );
                                    send |= edit.changed()
                                        && self.db.settings.auto_paste
                                        && ui.input(|i| {
                                            i.events
                                                .iter()
                                                .any(|e| matches!(e, egui::Event::Paste(_)))
                                        });
                                    send |= edit.lost_focus()
                                        && ui.input(|i| i.key_pressed(egui::Key::Enter));
                                    if action_button(ui, "Colar link", false, 88.) {
                                        self.url = clipboard();
                                        send |= self.db.settings.auto_paste;
                                    }
                                });
                            });
                        let ready = !self.url.trim().is_empty();
                        ui.allocate_ui_with_layout(
                            vec2(bw, h),
                            Layout::left_to_right(Align::Center),
                            |ui| {
                                send |= ui
                                    .add_enabled(
                                        ready,
                                        Button::new(
                                            bold(
                                                &format!(
                                                    "\u{e896}   Baixar {}",
                                                    self.db.settings.audio_format.to_uppercase()
                                                ),
                                                13.,
                                            )
                                            .color(
                                                if ready {
                                                    Color::WHITE
                                                } else {
                                                    ui.visuals().text_color()
                                                },
                                            ),
                                        )
                                        .fill(if ready {
                                            BLUE
                                        } else {
                                            ui.visuals().widgets.inactive.bg_fill
                                        })
                                        .min_size(vec2(bw, h))
                                        .corner_radius(12),
                                    )
                                    .clicked();
                            },
                        );
                    },
                );
                if !compact {
                    ui.horizontal(|ui| {
                        ui.small("•   Vídeos, playlists e Shorts. Pode mandar.");
                        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                            let folder = self
                                .db
                                .settings
                                .destination
                                .file_name()
                                .unwrap_or_default()
                                .to_string_lossy();
                            ui.small(format!(
                                "{}     |     {}",
                                quality(&self.db.settings),
                                folder.chars().take(22).collect::<String>()
                            ));
                        });
                    });
                }
                let input = self.url.split_whitespace().collect::<Vec<_>>();
                if input.len() == 1
                    && let Some(l) = parse(&self.url)
                    && self.dialog.is_none()
                    && (send || l.list.is_some())
                {
                    if let Err(e) = self.submit(ctx, l) {
                        self.notice = e.to_string()
                    }
                } else if send {
                    let links: Vec<_> = input
                        .iter()
                        .map(|u| parse(u).filter(|l| l.list.is_none()).and_then(|l| l.video))
                        .collect();
                    if links.is_empty() || links.contains(&None) {
                        self.notice = "Use links de vídeos válidos ou uma playlist por vez.".into()
                    } else {
                        let total = links.len();
                        let mut n = 0;
                        for url in links.into_iter().flatten() {
                            if self
                                .enqueue(url, "Música do YouTube".into(), None, None, 0)
                                .is_ok()
                            {
                                n += 1
                            }
                        }
                        self.notice = format!(
                            "{n} de {total} na fila • os demais já existem ou excedem o limite."
                        );
                        self.url.clear();
                    }
                }
            };
            panel(ui)
                .inner_margin(egui::Margin::symmetric(
                    if wide { 24 } else { 15 },
                    if compact { 11 } else { 21 },
                ))
                .show(ui, card);
            if !compact {
                ui.add_space(14.)
            }
            ui.allocate_ui_with_layout(
                vec2(ui.available_width(), 28.),
                if stack {
                    Layout::top_down(Align::Min)
                } else {
                    Layout::left_to_right(Align::Center)
                },
                |ui| {
                    ui.horizontal(|ui| {
                        ui.label(bold("Sua coleção começa aqui", 14.));
                        ui.small(self.db.jobs.len().to_string());
                    });
                    ui.with_layout(
                        if stack {
                            Layout::left_to_right(Align::Center)
                        } else {
                            Layout::right_to_left(Align::Center)
                        },
                        |ui| {
                            if action_button(ui, "Abrir pasta", false, 97.) {
                                folder(&self.db.settings.destination)
                            }
                            if self.db.jobs.iter().any(|j| j.status == Completed)
                                && ui.button("\u{e74d}  Limpar concluídos").clicked()
                            {
                                let ids = self
                                    .db
                                    .jobs
                                    .iter()
                                    .filter(|j| j.status == Completed)
                                    .map(|j| j.id.clone())
                                    .collect();
                                self.action(&ids, "Remover")
                            }
                            if !self.undo.is_empty() && ui.button("Desfazer").clicked() {
                                for (i, j) in self.undo.drain(..) {
                                    self.db.jobs.insert(i.min(self.db.jobs.len()), j)
                                }
                                self.dirty = true;
                            }
                        },
                    );
                },
            );
            let filter_width = ui.available_width();
            let sort = |app: &mut App, ui: &mut Ui| {
                pick(
                    ui,
                    "order",
                    &mut app.order,
                    &["Ordem da fila", "Recentes", "Título"],
                );
                if ui.button("Selecionar").clicked() {
                    app.select_mode = !app.select_mode;
                    if !app.select_mode {
                        app.selected.clear()
                    }
                }
            };
            ui.horizontal(|ui| {
                ui.spacing_mut().interact_size.y = 31.;
                pick(
                    ui,
                    "filter",
                    &mut self.filter,
                    &[
                        "Todos",
                        "Em progresso",
                        "Na fila",
                        "Pausados",
                        "Falhas",
                        "Cancelados",
                        "Concluídos",
                    ],
                );
                ui.add(
                    egui::TextEdit::singleline(&mut self.query)
                        .margin(6.)
                        .desired_width(filter_width - if stack { 222. } else { 459. })
                        .hint_text("Pesquisar título ou artista…"),
                );
                if !stack {
                    sort(self, ui)
                }
            });
            if stack {
                ui.horizontal(|ui| sort(self, ui));
            }
            if self.select_mode {
                ui.horizontal_wrapped(|ui| {
                    ui.label(format!("{} itens", self.selected.len()));
                    if ui.button("Marcar visíveis").clicked() {
                        self.selected = self
                            .visible()
                            .iter()
                            .map(|&i| self.db.jobs[i].id.clone())
                            .collect()
                    }
                    for a in [
                        "Pausar",
                        "Retomar",
                        "Tentar novamente",
                        "Cancelar",
                        "Remover",
                    ] {
                        if ui.button(a).clicked() {
                            self.action(&self.selected.clone(), a)
                        }
                    }
                    if ui.button("Sair").clicked() {
                        self.selected.clear();
                        self.select_mode = false
                    }
                });
            }
            let mut counts = [0; 6];
            for j in &self.db.jobs {
                counts[j.status.rank() as usize] += 1
            }
            ui.small(format!("Em progresso  {}    •    Na fila  {}    •    Pausados  {}    •    Falhas  {}    •    Concluídos  {}",counts[0],counts[1],counts[2],counts[3],counts[5]));
            ui.allocate_ui_with_layout(
                vec2(
                    ui.available_width(),
                    (ui.available_height() - if compact { 0. } else { 36. }).max(65.),
                ),
                Layout::top_down(Align::Min),
                |ui| self.rows(ui),
            );
            if !compact {
                ui.small(format!("\u{e73e}   Suas músicas ficam salvas no seu computador. Até {} download(s) ao mesmo tempo.",self.db.settings.max_concurrent_downloads));
            }
        };
        Frame::new()
            .inner_margin(egui::Margin::symmetric(inset as i8, 0))
            .show(ui, body);
        ui.separator();
        ui.horizontal(|ui| {
            ui.add_space(header);
            if self.save_error.is_none() && self.notice.is_empty() {
                ui.small("Pronto para a sua próxima descoberta");
            }
            if let Some(e) = &self.save_error {
                ui.colored_label(ui.visuals().error_fg_color, e);
            } else {
                let msg = if self.notice.is_empty() {
                    String::new()
                } else {
                    self.notice.clone()
                };
                if !msg.is_empty() {
                    ui.add(Label::new(msg).truncate());
                }
            }
            ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                ui.add_space(header);
                ui.small(format!("Menos cliques. Mais música.     v{VERSION}"));
            });
        });
    }
    pub(super) fn visible(&self) -> Vec<usize> {
        let q = self.query.to_lowercase();
        let mut order: Vec<_> = self
            .db
            .jobs
            .iter()
            .enumerate()
            .filter(|(_, j)| {
                (self.filter == 0 || self.filter == j.status.rank() as usize + 1)
                    && (q.is_empty()
                        || j.title.to_lowercase().contains(&q)
                        || j.channel.to_lowercase().contains(&q))
            })
            .map(|(i, _)| i)
            .collect();
        order.sort_by(|&a, &b| {
            let x = &self.db.jobs[a];
            let y = &self.db.jobs[b];
            x.status
                .rank()
                .cmp(&y.status.rank())
                .then_with(|| match self.order {
                    1 => y.created_at.cmp(&x.created_at),
                    2 => x.title.cmp(&y.title),
                    _ => a.cmp(&b),
                })
        });
        order
    }
    fn rows(&mut self, ui: &mut Ui) {
        let indices = self.visible();
        if indices.is_empty() {
            panel(ui).show(ui, |ui| {
                ui.set_width(ui.available_width());
                let h = ui.available_height().min(195.);
                ui.set_height(h);
                ui.vertical_centered(|ui| {
                    ui.add_space(((h - 100.) * 0.5).max(0.));
                    if h > 110. {
                        ui.label(Text::new("♫").size(27.).color(BLUE));
                    }
                    ui.label(bold(
                        if self.db.jobs.is_empty() {
                            "Dê play na sua coleção."
                        } else {
                            "Nenhum resultado"
                        },
                        14.,
                    ));
                    ui.small("Cole um link acima. A gente cuida do resto.");
                    if ui.button("Limpar filtros").clicked() {
                        self.query.clear();
                        self.filter = 0
                    }
                });
            });
            return;
        }
        let mut action = None;
        let mut shift = None;
        let mut movement = None;
        ScrollArea::vertical()
            .auto_shrink([false, false])
            .show_rows(ui, 82., indices.len(), |ui, range| {
                for row in range {
                    let i = indices[row];
                    let j = &self.db.jobs[i];
                    let mut selected = self.selected.contains(&j.id);
                    let dark = ui.visuals().dark_mode;
                    let rgb = Color::from_rgb;
                    let accent = match j.status.rank() {
                        0 => {
                            if dark {
                                rgb(114, 198, 255)
                            } else {
                                BLUE
                            }
                        }
                        1 => {
                            if dark {
                                rgb(240, 203, 125)
                            } else {
                                rgb(150, 87, 0)
                            }
                        }
                        3 => ui.visuals().error_fg_color,
                        5 => {
                            if dark {
                                rgb(98, 217, 160)
                            } else {
                                rgb(0, 121, 80)
                            }
                        }
                        _ => ui.visuals().text_color(),
                    };
                    let card=ui.push_id(&j.id, |ui| {
                        panel(ui).inner_margin(9).show(ui, |ui| {
                            ui.set_width(ui.available_width());
                            ui.set_height(62.);
                            ui.horizontal_centered(|ui| {
                                if self.select_mode {
                                    if ui
                                        .checkbox(&mut selected, "")
                                        .on_hover_text("Selecionar faixa")
                                        .changed()
                                    {
                                        if selected {
                                            self.selected.insert(j.id.clone());
                                        } else {
                                            self.selected.remove(&j.id);
                                        }
                                    }
                                } else {
                                    let movable=matches!(j.status,Queued|Paused);
                                    let grip=ui.add_enabled(movable,Button::new("\u{e700}").frame(false).sense(egui::Sense::click_and_drag()))
                                        .on_hover_cursor(egui::CursorIcon::Grab)
                                        .on_hover_text(format!("Arraste para reordenar ou clique para priorizar {}",j.title));
                                    if movable {grip.dnd_set_drag_payload(j.id.clone());}
                                    if grip.clicked(){shift=Some(i)}
                                }
                                if ui.available_width() > 500. {
                                    let img =
                                        j.other.get("thumbnail").and_then(Value::as_str).filter(
                                            |s| {
                                                s.starts_with("https://i.ytimg.com/")
                                                    || s.starts_with("https://i.ytimg.com_vi/")
                                            },
                                        );
                                    if let Some(url) = img {
                                        ui.add(
                                            egui::Image::new(url)
                                                .fit_to_exact_size(vec2(48., 48.))
                                                .corner_radius(8),
                                        );
                                    } else {
                                        let (rect, _) = ui.allocate_exact_size(
                                            vec2(48., 48.),
                                            egui::Sense::hover(),
                                        );
                                        ui.painter().rect_filled(rect, 9, rgb(41, 69, 94));
                                        ui.painter().text(
                                            rect.center(),
                                            egui::Align2::CENTER_CENTER,
                                            "♫",
                                            egui::FontId::proportional(22.),
                                            Color::WHITE,
                                        );
                                    }
                                }
                                let w = ui.available_width();
                                ui.allocate_ui_with_layout(
                                    vec2((w - 350.).max(100.), 62.),
                                    Layout::top_down(Align::Min),
                                    |ui| {
                                        ui.set_width((w - 350.).max(100.));
                                        ui.spacing_mut().item_spacing.y = 1.;
                                        ui.add_space(
                                            if j.status.rank() == 0 || j.status == Paused || j.error.is_some() {
                                                3.
                                            } else {
                                                10.
                                            },
                                        );
                                        ui.add(Label::new(bold(&j.title, 14.)).truncate());
                                        let meta = format!(
                                            "{}  •  {}  •  {}",
                                            j.channel,
                                            j.audio_format.to_uppercase(),
                                            if j.audio_format != "mp3" {
                                                "Original".into()
                                            } else if j.best_quality {
                                                "VBR".into()
                                            } else {
                                                format!("{}k", j.quality)
                                            }
                                        );
                                        let meta = if let Some(seconds) = j.other.get("duration").and_then(Value::as_f64) {
                                            let n = seconds as u64;
                                            let duration = if n >= 3600 {format!("{}:{:02}:{:02}", n/3600,n/60%60,n%60)} else {format!("{}:{:02}",n/60,n%60)};
                                            format!("{meta}  •  {duration}")
                                        } else {meta};
                                        ui.add(Label::new(Text::new(&meta).small()).truncate()).on_hover_text(meta);
                                        if let Some(e) = &j.error {
                                            ui.add(
                                                Label::new(Text::new(e).small().color(accent))
                                                    .truncate(),
                                            )
                                            .on_hover_text(e);
                                        } else if j.status.rank() == 0 || j.status == Paused {
                                            ui.add(
                                                egui::ProgressBar::new(j.progress as f32 / 100.)
                                                    .desired_height(5.)
                                                    .fill(BLUE)
                                                    .animate(j.progress == 0. && j.status != Paused),
                                            );
                                            let detail = if j.status == Paused {
                                                format!("Pausado   •   {:.0}%", j.progress)
                                            } else {
                                                let eta = if j.eta > 0. { format!("{:.0} s", j.eta) } else { "Calculando…".into() };
                                                format!("{:.1} MB/s   •   {:.0}%   •   {eta}", j.speed / 1e6, j.progress)
                                            };
                                            ui.add(Label::new(Text::new(&detail).small()).truncate()).on_hover_text(detail);
                                        }
                                    },
                                );
                                ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                                    ui.menu_button("•••", |ui| {
                                        if let Some(err)=&j.error && err.contains("autenticação"){ui.label("Confira o vídeo no YouTube. A sessão do Chrome não é compartilhada.");}
                                        if ui.button("Copiar link").clicked() {
                                            ui.ctx().copy_text(j.url.clone());
                                            ui.close_menu()
                                        }
                                        if ui.button("Abrir no YouTube").clicked() {
                                            if let Some(l) = parse(&j.url) {
                                                let _ = open::that_detached(l.url);
                                            }
                                            ui.close_menu()
                                        }
                                        if let Some(err) = &j.error
                                            && ui.button("Copiar diagnóstico").clicked()
                                        {
                                            ui.ctx().copy_text(err.clone());
                                            ui.close_menu()
                                        }
                                        if let Some(p) = &j.file_path
                                            && engine::safe(&j.destination, p)
                                            && ui.button("Abrir arquivo").clicked()
                                        {
                                            let _ = open::that_detached(p);
                                            ui.close_menu()
                                        }
                                        if j.status.rank() <= 1 && ui.button("Remover da fila").clicked() {
                                            action = Some((j.id.clone(), "Remover"));
                                            ui.close_menu()
                                        }
                                        if j.status == Queued
                                            && ui.button("Mover para o início").clicked()
                                        {
                                            shift = Some(i);
                                            ui.close_menu()
                                        }
                                        if j.status == Paused && ui.button("Cancelar").clicked() {
                                            action = Some((j.id.clone(), "Cancelar"));
                                            ui.close_menu()
                                        }
                                    });
                                    let a = if j.status.rank() <= 1 {
                                        "Cancelar"
                                    } else {
                                        "Remover"
                                    };
                                    if if a == "Remover" {
                                        action_button(ui, a, true, 72.)
                                    } else {
                                        ui.add_sized([72., 28.], Button::new(a)).clicked()
                                    } {
                                        action = Some((j.id.clone(), a))
                                    }
                                    let a = match j.status {
                                        Paused => "Retomar",
                                        Completed => "Abrir pasta",
                                        Cancelled | Error => "Tentar novamente",
                                        _ => "Pausar",
                                    };
                                    if action_button(ui, a, false, 112.) {
                                        if j.status == Completed {
                                            folder(&j.destination)
                                        } else {
                                            action = Some((j.id.clone(), a))
                                        }
                                    }
                                    ui.vertical_centered(|ui| {
                                        ui.spacing_mut().item_spacing.y = 1.;
                                        ui.add_space(19.);
                                        let fill = match j.status.rank() {
                                            0 => {
                                                if dark {
                                                    rgb(23, 54, 83)
                                                } else {
                                                    rgb(226, 242, 255)
                                                }
                                            }
                                            1 => {
                                                if dark {
                                                    rgb(54, 44, 26)
                                                } else {
                                                    rgb(255, 241, 208)
                                                }
                                            }
                                            3 => {
                                                if dark {
                                                    rgb(56, 36, 43)
                                                } else {
                                                    rgb(251, 236, 239)
                                                }
                                            }
                                            5 => {
                                                if dark {
                                                    rgb(23, 56, 45)
                                                } else {
                                                    rgb(226, 245, 235)
                                                }
                                            }
                                            _ => ui.visuals().widgets.inactive.bg_fill,
                                        };
                                        Frame::new()
                                            .fill(fill)
                                            .corner_radius(8)
                                            .inner_margin(egui::Margin::symmetric(7, 3))
                                            .show(ui, |ui| {
                                                let icon = match j.status.rank() {
                                                    0 => "\u{e896}",
                                                    1 => "\u{e823}",
                                                    5 => "\u{e73e}",
                                                    3 => "!",
                                                    _ => "\u{e769}",
                                                };
                                                ui.label(
                                                    bold(
                                                        &format!("{icon}  {}", j.status.label()),
                                                        10.5,
                                                    )
                                                    .color(accent),
                                                );
                                            });
                                    });
                                });
                            });
                        });
                    }).response;
                    if matches!(j.status,Queued|Paused) && card.dnd_hover_payload::<String>().is_some(){
                        ui.painter().rect_stroke(card.rect,14,Stroke::new(2_f32,BLUE),egui::StrokeKind::Inside);
                        if let Some(source)=card.dnd_release_payload::<String>(){movement=Some((source,j.id.clone()));}
                    }
                }
            });
        if let Some((from, to)) = movement {
            self.reorder(&from, &to)
        }
        if let Some((id, a)) = action {
            self.action(&HashSet::from([id]), a)
        }
        if let Some(i) = shift {
            let j = self.db.jobs.remove(i);
            self.db.jobs.insert(0, j);
            self.order = 0;
            self.dirty = true
        }
    }

    fn modal(&mut self, ctx: &egui::Context) {
        let Some(mut d) = self.dialog.take() else {
            return;
        };
        let mut close = false;
        let settings = matches!(d, Dialog::Settings);
        let id = egui::Id::new(if settings { "settings" } else { "dialog" });
        let mut modal = egui::Modal::new(id).backdrop_color(if ctx.style().visuals.dark_mode {
            Color::from_black_alpha(174)
        } else {
            Color::from_rgba_unmultiplied(13, 32, 48, 112)
        });
        if settings {
            modal = modal.area(
                egui::Modal::default_area(id).anchor(egui::Align2::RIGHT_CENTER, vec2(0., 0.)),
            )
        }
        let body = |ui: &mut Ui| {
            ui.set_width(if settings { 365. } else { 448. });
            if settings {
                ui.set_height(ctx.screen_rect().height() - 50.)
            }
            match &mut d {
                Dialog::Choice(l) => {
                    ui.label(bold("O que você quer baixar?", 22.));
                    ui.label(if l.list.as_ref().is_some_and(|id|id.starts_with("RD")){"O YouTube gerou um Mix para esta música. Você pode baixar só a faixa atual ou revisar as faixas disponíveis do Mix."}else{"Esta música faz parte de uma playlist. Baixe só a faixa atual ou revise as músicas da playlist."});
                    ui.add_space(6.);
                    ui.horizontal(|ui| {
                        if ui
                            .add_sized(
                                [218., 42.],
                                Button::new(bold("Só esta música", 13.).color(Color::WHITE))
                                    .fill(BLUE),
                            )
                            .clicked()
                        {
                            if let Some(v) = l.video.clone() {
                                self.notice =
                                    match self.enqueue(v, "Música do YouTube".into(), None, None, 0)
                                    {
                                        Ok(_) => "Música adicionada.".into(),
                                        Err(e) => e.to_string(),
                                    }
                            }
                            close = true
                        }
                        if ui
                            .add_sized([218., 42.], Button::new("Playlist completa"))
                            .clicked()
                        {
                            self.analyze(ctx, l.clone());
                            close = true
                        }
                    });
                    ui.small("Você poderá revisar e selecionar até 100 faixas.");
                }
                Dialog::Inspect(_, _) => {
                    ui.horizontal(|ui| {
                        ui.spinner();
                        ui.heading("Analisando link…");
                    });
                }
                Dialog::Tracks(l, title, tracks, unavailable) => {
                    ui.heading(title.as_str());
                    if *unavailable > 0 {
                        ui.small(format!("{unavailable} faixa(s) indisponíveis omitidas."));
                    }
                    let count = tracks.iter().filter(|t| t.3).count();
                    ui.horizontal(|ui| {
                        ui.label(format!("{count} de {} disponíveis", tracks.len()));
                        if ui.button("Todas").clicked() {
                            for t in tracks.iter_mut() {
                                t.3 = true
                            }
                        }
                        if ui.button("Nenhuma").clicked() {
                            for t in tracks.iter_mut() {
                                t.3 = false
                            }
                        }
                    });
                    ScrollArea::vertical()
                        .max_height(ctx.screen_rect().height() * 0.44)
                        .show(ui, |ui| {
                            for (n, _, t, sel) in tracks.iter_mut() {
                                ui.checkbox(sel, format!("{n:02}  {t}"));
                            }
                        });
                    if primary(ui, "Adicionar selecionadas à fila") && count > 0 {
                        let mut added = 0;
                        let mut why = String::new();
                        for (n, v, t, sel) in tracks.iter() {
                            if *sel {
                                match self.enqueue(
                                    v.clone(),
                                    t.clone(),
                                    l.list.clone(),
                                    l.list.as_ref().map(|_| title.clone()),
                                    if l.list.is_some() { *n } else { 0 },
                                ) {
                                    Ok(_) => added += 1,
                                    Err(e) => why = e.to_string(),
                                }
                            }
                        }
                        self.notice = format!("{added} de {count} adicionadas. {why}");
                        close = true
                    }
                }
                Dialog::Update(r) => {
                    ui.heading(format!("Atualização • {}", r.version));
                    ui.label("O aplicativo verifica o SHA-256 antes de aplicar a atualização. Aguarde os downloads ou pause a fila.");
                    if self.active.is_empty()
                        && !self.maintenance
                        && !self.isolated
                        && primary(ui, "Baixar e atualizar")
                        && self.persist()
                    {
                        let r = r.clone();
                        self.maintenance = true;
                        self.release = None;
                        self.notice = "Baixando atualização…".into();
                        self.work(ctx, move || {
                            Event::Maintained(updates::apply(&r).unwrap_or_else(|e| e.to_string()))
                        });
                        close = true
                    }
                }
                Dialog::Settings => {
                    ui.horizontal(|ui| {
                        ui.label(bold("Do seu jeito.", 22.));
                        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                            if primary(ui, "Salvar") {
                                if let Some(draft) = self.draft.take() {
                                    self.db.settings = draft;
                                    self.dirty = true;
                                }
                                close = true
                            }
                            if ui.button("Cancelar").clicked() {
                                close = true
                            }
                        });
                    });
                    ui.small("Pequenos ajustes, a sua experiência.");
                    ScrollArea::vertical()
                        .max_height(ctx.screen_rect().height() - 171.)
                        .show(ui, |ui| self.settings(ui));
                    ui.add(Label::new(&self.notice).truncate());
                }
            }
            if !matches!(d, Dialog::Settings) && ui.button("Cancelar").clicked() {
                close = true
            }
        };
        let response = modal
            .frame(
                Frame::window(&ctx.style())
                    .inner_margin(24)
                    .corner_radius(if settings { 0 } else { 16 }),
            )
            .show(ctx, body);
        if close || response.should_close() {
            if let Dialog::Inspect(_, s) = &d {
                s.store(true, Ordering::Relaxed)
            }
            if matches!(d, Dialog::Settings) {
                self.draft = None;
                self.token.clear();
                self.persist();
            } else {
                self.url.clear()
            }
        } else if self.dialog.is_none() {
            self.dialog = Some(d)
        }
    }
    fn settings(&mut self, ui: &mut Ui) {
        let s = self.draft.get_or_insert_with(|| self.db.settings.clone());
        ui.label(bold("Um lugar para suas músicas", 15.));
        ui.horizontal(|ui| {
            if ui.button("Escolher pasta").clicked()
                && let Some(p) = rfd::FileDialog::new()
                    .set_directory(&s.destination)
                    .pick_folder()
            {
                s.destination = p
            }
            ui.add(Label::new(s.destination.display().to_string()).truncate());
        });
        ui.horizontal(|ui| {
            ui.label(bold("Qualidade do áudio", 14.));
            for f in ["mp3", "m4a", "opus"] {
                ui.selectable_value(&mut s.audio_format, f.into(), f.to_uppercase());
            }
        });
        if s.audio_format == "mp3" {
            ui.horizontal_wrapped(|ui| {
                ui.selectable_value(&mut s.best_quality, true, "Melhor • VBR");
                for q in [128, 192, 256, 320] {
                    if ui
                        .selectable_label(!s.best_quality && s.quality == q, format!("{q}k"))
                        .clicked()
                    {
                        s.best_quality = false;
                        s.quality = q
                    }
                }
            });
        }
        ui.separator();
        ui.label(bold("Tags e nomes", 15.));
        ui.horizontal_wrapped(|ui| {
            for (k, t) in [
                ("title", "Título"),
                ("artist-title", "Artista + título"),
                ("track-title", "Nº + título"),
            ] {
                ui.selectable_value(&mut s.naming_pattern, k.into(), t);
            }
        });
        ui.horizontal(|ui| {
            ui.checkbox(&mut s.embed_cover, "Incluir capa");
            ui.checkbox(&mut s.number_tracks, "Numerar faixas");
        });
        ui.add(
            egui::Slider::new(&mut s.max_concurrent_downloads, 1..=8).text("Downloads simultâneos"),
        );
        ui.collapsing("Perfis de áudio e destino",|ui|{
 ui.horizontal(|ui|{
 ui.add(egui::TextEdit::singleline(&mut self.profile).hint_text("Nome do perfil"));
 if ui.button("Salvar perfil").clicked()&&!self.profile.trim().is_empty()&&s.profiles.len()<6{
 s.profiles.push(json!({"id":store::id(),"name":self.profile,"audioFormat":s.audio_format,"destination":s.destination,"quality":s.quality,"bestQuality":s.best_quality,"namingPattern":s.naming_pattern,"embedCover":s.embed_cover,"numberTracks":s.number_tracks}));self.profile.clear()
 }});
 s.profiles.retain(|p|!ui.horizontal(|ui|{ui.label(p["name"].as_str().unwrap_or("Perfil"));ui.button("Remover").clicked()}).inner);
 });
        ui.separator();
        ui.horizontal(|ui| {
            ui.label("Tema");
            for (k, t) in [
                ("dark", "Escuro"),
                ("light", "Claro"),
                ("system", "Sistema"),
            ] {
                ui.selectable_value(&mut s.theme, k.into(), t);
            }
        });
        ui.label(bold("Pequenas conveniências", 15.));
        ui.checkbox(
            &mut s.auto_paste,
            "Iniciar ao colar ou soltar um link válido",
        );
        ui.checkbox(
            &mut s.notifications,
            "Notificar quando o aplicativo estiver em segundo plano",
        );
        ui.checkbox(&mut s.history, "Guardar histórico das últimas 100 músicas");
        ui.separator();
        ui.label(bold("Atualizações do YTMusicRush", 15.));
        ui.small(format!("Versão {VERSION} • Releases públicas do GitHub"));
        ui.checkbox(&mut s.check_app_updates, "Verificar atualizações ao abrir");
        let file = self.path.with_file_name("github-access.bin");
        if !self.isolated {
            panel(ui).show(ui, |ui| {
                ui.collapsing("Acesso opcional ao GitHub", |ui| {
                    ui.small("Usado somente se a consulta pública atingir o limite do GitHub.");
                    let mut cli = s
                        .extra
                        .get("useGitHubCli")
                        .and_then(Value::as_bool)
                        .unwrap_or(false);
                    if ui
                        .checkbox(&mut cli, "Usar sessão local do GitHub CLI")
                        .changed()
                    {
                        s.extra.insert("useGitHubCli".into(), json!(cli));
                    }
                    ui.add(
                        egui::TextEdit::singleline(&mut self.token)
                            .password(true)
                            .hint_text("Token pessoal opcional"),
                    );
                    ui.horizontal(|ui| {
                        if ui.button("Salvar token").clicked() {
                            self.notice = match credentials::save(&file, &self.token) {
                                Ok(()) => "Token protegido pelo Windows.".into(),
                                Err(e) => e.to_string(),
                            };
                            self.token.clear()
                        }
                        if file.is_file() && ui.button("Remover token").clicked() {
                            self.notice = match std::fs::remove_file(&file) {
                                Ok(()) => "Token removido.".into(),
                                Err(e) => e.to_string(),
                            }
                        }
                    });
                });
            });
        }
        for (k, label) in [
            (Kind::App, "Aplicativo"),
            (Kind::Engine, "yt-dlp"),
            (Kind::Media, "FFmpeg e ffprobe"),
        ] {
            ui.horizontal(|ui| {
                ui.label(label);
                if ui.button("Verificar versão").clicked() {
                    self.notice = "Verificando…".into();
                    self.check(ui.ctx(), k)
                }
                if k != Kind::App
                    && self.active.is_empty()
                    && !self.isolated
                    && !self.maintenance
                    && ui.button("Restaurar anterior").clicked()
                {
                    self.maintenance = true;
                    self.work(ui.ctx(), move || {
                        Event::Maintained(match updates::restore(k) {
                            Ok(_) => "Versão restaurada".into(),
                            Err(e) => format!("Restauração indisponível • {e}"),
                        })
                    });
                }
            });
        }
        if let Some(r) = self.release.clone()
            && primary(ui, &format!("Atualizar para {}", r.version))
        {
            self.draft = None;
            self.token.clear();
            self.dialog = Some(Dialog::Update(r))
        }
        ui.horizontal_wrapped(|ui| {
            if ui.button("Diagnóstico").clicked() {
                self.work(ui.ctx(), || {
                    Event::Notice(
                        ["yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe", "node.exe"]
                            .iter()
                            .map(|n| {
                                format!(
                                    "{} {}",
                                    n.trim_end_matches(".exe"),
                                    updates::installed(n).unwrap_or_else(|_| "indisponível".into())
                                )
                            })
                            .collect::<Vec<_>>()
                            .join(" • "),
                    )
                })
            }
            if ui.button("Copiar diagnóstico").clicked() {
                ui.ctx()
                    .copy_text(format!("YTMusicRush {VERSION} • {}", self.notice))
            }
            if ui.button("Pasta da extensão").clicked() {
                let _ = open::that_detached(home().join("ChromeExtension"));
            }
        });
    }
}

fn bold(t: &str, size: f32) -> Text {
    Text::new(t)
        .font(egui::FontId::new(
            size,
            egui::FontFamily::Name("emphasis".into()),
        ))
        .strong()
}
pub fn fonts(ctx: &egui::Context) {
    let mut fonts = egui::FontDefinitions::default();
    let emphasis = egui::FontFamily::Name("emphasis".into());
    fonts.families.insert(
        emphasis.clone(),
        fonts.families[&egui::FontFamily::Proportional].clone(),
    );
    if let Some(root) = std::env::var_os("SystemRoot") {
        for (file, family) in [
            ("segoeui.ttf", egui::FontFamily::Proportional),
            ("seguisb.ttf", emphasis),
        ] {
            if let Ok(bytes) = std::fs::read(PathBuf::from(&root).join("Fonts").join(file)) {
                fonts
                    .font_data
                    .insert(file.into(), egui::FontData::from_owned(bytes).into());
                fonts
                    .families
                    .get_mut(&family)
                    .unwrap()
                    .insert(0, file.into());
            }
        }
    }
    if let Some(root) = std::env::var_os("SystemRoot")
        && let Ok(bytes) = std::fs::read(PathBuf::from(root).join("Fonts/segmdl2.ttf"))
    {
        fonts
            .font_data
            .insert("symbols".into(), egui::FontData::from_owned(bytes).into());
        for f in fonts.families.values_mut() {
            f.insert(1, "symbols".into());
        }
    }
    ctx.set_fonts(fonts)
}

fn action_button(ui: &mut Ui, label: &str, remove: bool, width: f32) -> bool {
    let dark = ui.visuals().dark_mode;
    let rgb = Color::from_rgb;
    let (bg, fg) = match (remove, dark) {
        (false, true) => (rgb(23, 54, 83), rgb(114, 198, 255)),
        (false, false) => (rgb(226, 242, 255), rgb(0, 101, 184)),
        (true, true) => (rgb(56, 36, 43), rgb(255, 146, 146)),
        (true, false) => (rgb(251, 236, 239), rgb(189, 45, 54)),
    };
    let icon = match label {
        "Colar link" => "\u{e77f}",
        "Remover" => "\u{e74d}",
        "Abrir pasta" => "\u{e8b7}",
        "Pausar" => "\u{e769}",
        "Retomar" => "\u{e768}",
        _ => "",
    };
    ui.add_sized(
        [width, 29.],
        Button::new(bold(&format!("{icon}  {label}"), 11.).color(fg))
            .fill(bg)
            .corner_radius(8),
    )
    .clicked()
}
fn cloud(ui: &mut Ui, accent: Color) {
    let (rect, _) = ui.allocate_exact_size(vec2(45., 45.), egui::Sense::hover());
    let p = ui.painter();
    p.rect_filled(rect, 13, accent.gamma_multiply(0.10));
    p.rect_stroke(
        rect,
        13,
        Stroke::new(1_f32, accent.gamma_multiply(0.5)),
        egui::StrokeKind::Inside,
    );
    let c = rect.center();
    let line = Stroke::new(1.55_f32, accent);
    let path = [
        (-6., 4.),
        (-9., 3.),
        (-11., 0.),
        (-11., -3.),
        (-9., -5.),
        (-7., -6.),
        (-5., -10.),
        (-1., -12.),
        (3., -11.),
        (6., -9.),
        (7., -6.),
        (10., -5.),
        (12., -2.),
        (12., 1.),
        (10., 4.),
        (7., 4.),
    ];
    p.add(egui::Shape::line(
        path.map(|(x, y)| c + vec2(x, y)).to_vec(),
        line,
    ));
    p.arrow(c + vec2(0., -1.), vec2(0., 12.), line);
}
