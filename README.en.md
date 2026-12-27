# OrbitAtlas

[中文版](README.md) · [Windows installer](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.5/OrbitAtlas-v1.4.5-Setup.exe) · [Portable edition and checksums](https://github.com/StarlitPupils/OrbitAtlas/releases/latest) · [v1.4.5 release notes](releases/v1.4.5.md)

OrbitAtlas is a Windows study planner with a Chinese interface. Track reading and practice, find missing prerequisites, and use skill charts to decide what to study next. **Cross-subject progress works offline. Your study records stay on your computer.**

The three built-in subjects cover 1,068 offline topics in 185 branches. Each has completed, planned and active shelves, a roadmap, an assessment view and a topic catalog. You can also create subjects of your own.

| Subject | Dimensions | Branches | Offline topics | Undergraduate | Master's | Doctoral | Postdoctoral |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Computer Science and Artificial Intelligence | 8 | 63 | 341 | 155 | 130 | 40 | 16 |
| Mathematics | 8 | 58 | 343 | 119 | 146 | 50 | 28 |
| Physics | 8 | 64 | 384 | 132 | 131 | 93 | 28 |

![Computer science and AI star map with a suggested next step and textbook](orbitatlas-ue.png)

## v1.4.5 · Your first completed book

Finishing the first book in an empty library earns **10 reading points**. Linked topics contribute additional knowledge points. In computing, *Pro Git* now yields **11.2 overall points**, up from 0.00133 in v1.4.4. *Distributed Systems* yields **17.4** and *Designing Data-Intensive Applications* yields **17.9**.

All 455 combinations of books and subjects scored between 10 and 20 in independent first-book tests with default topic coverage. The median was 12.54. Later gains depend on prior progress, overlap and self-test results.

The assessment screen and exported chart show reading and knowledge points separately. Existing libraries recalculate on load. Unlinked books earn reading points only. Choose 编辑 → 选择知识点 to link the topics you studied.

### Reading previews

In 正在学习 → 更新进度, enter the page number and choose **预览进度** to see the progress bar, percentage, remaining pages and tracked topic count. With enough history, the panel estimates the duration and finish time. Only 保存记录 saves the update and synchronizes progress.

### Clearer text in small windows

At 960 × 540 the bookshelf and forms reflow to keep titles, notes, page counts and controls readable. Navigation labels, numbers and chart text align to the output pixel grid. If route nodes get too small, secondary lines disappear first. Zoom in with the wheel to restore them.

**Type and scale**　OrbitAtlas streams the regular and bold faces of Microsoft YaHei UI from Windows when available. It falls back to the UE5 font family. The installer contains no Windows font files. Set 界面缩放 to 80–150% in 设置. A minimum text size protects compact views, so some labels stop shrinking at lower scales.

![Book titles, progress, forecasts and controls in a 960 × 540 window](orbitatlas-compact.png)

Switch subjects at the top. The sidebar groups workspace shortcuts, the six subject modules and study tools. Completed, planned and in-progress shelves show record counts. Choose 返回, Esc or Alt + Left to go back one step. Leaving an editor prompts you to keep editing or discard changes.

- **Explore a subject.** Drag the model to rotate it, scroll to zoom and select a dimension to see a study recommendation. Computing uses a neural mesh, [mathematics](orbitatlas-math.png) a trefoil knot and [physics](orbitatlas-physics.png) a set of atomic orbits. Press Space to pause motion.
- **Find a starting point.** Press F1 for [AI 导学](orbitatlas-guide.png). Try 我想学分布式系统，应该先学什么？ to find the prerequisites for distributed systems. Choose a result to see a task and textbook, then use 加入计划 to select books. The two shortcuts suggest what to study next or review weak topics.
- **Track reading.** Press F2 to open [阅读进度](reading-plan.png). Select a book, enter the current page and press Enter or 保存页码. Completed books move to 已学习.
- **Inspect an ability.** In 能力评估, click a radar label or a score row to open its subchart and supporting evidence. For larger groups, use 维度明细 for third-level charts.
- **Switch ratings.** Open 未学习, 路线图 → 下一步推荐, AI 导学 or 设置. Choose [independent scores or normalized shares](orbitatlas-ratings.png). Independent ratings are the default. Normalized shares total 100.0% per nonempty candidate group. The choice is saved locally across views.

The guide uses a local multinomial Naive Bayes classifier to identify the subject area. It retrieves topics and books from the current curriculum and uses prerequisites and progress to rank suggestions. Percentages indicate study suitability. The guide is designed for curriculum queries and has no general-purpose generative chat. Questions and study records stay on this PC.

[View subject templates](subjects.png)

### Display and performance

Use the top-right 全屏 / 窗口化 button, **F11** or **Alt + Enter** to toggle fullscreen. 设置 → 恢复窗口大小 restores a movable window. Fullscreen uses the current desktop resolution, including 3840 × 2160 on a 4K desktop. Drag the edges to resize, select auto-fit or a 720p–4K preset, or enter a size from 960 × 540 to 7680 × 4320. A window leaves room for the title bar and taskbar.

**UI scale**　Select 80–150% in settings, use Ctrl + plus or minus to adjust, or Ctrl + 0 to reset. Form fields and buttons reflow. Chart toolbars cap their scale to stay within the available width. Use the wheel to zoom charts independently. Size, scale and foreground frame preferences are saved locally.

| Setting | Animation cap | Suggested use |
| --- | ---: | --- |
| 节能 | 24 FPS | Reading, battery power |
| 均衡 (default) | 45 FPS | Everyday study |
| 流畅 | 60 FPS | Rotating models and panning routes |
| 高刷新 | 90 FPS | High-refresh displays |

Static pages target 1 Hz once input and notifications settle. Keyboard and mouse input can wake the renderer earlier. Star maps keep their selected animation cap. Active paths run at up to 24 FPS when idle. The renderer reuses geometry, precomputes curves and releases temporary buffers during reading. Pixel resolution, antialiasing and particle counts are retained. Actual frame rates depend on hardware. UE5 Slate draws the workspace. A windowless .NET process handles local data, scoring, tray actions and updates.

**Measured example**　Comparing v1.4.2 and v1.4.3 on the same PC at 960 × 540 and 100% scale, the visible strokes of the 正在学习 label in the settings sidebar spanned 13 pixel rows, up from 10 in v1.4.2. This measures pixel coverage for that label only. Installed fonts and display settings affect the result. [See the v1.4.2 resource comparison](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.2/README.en.md)

![Fullscreen and window settings](orbitatlas-settings.png)

![Book editing and topic coverage in UE5](orbitatlas-studio.png)

![Horizontal learning routes](orbitatlas-route.png)

## Install, update and uninstall

Use 64-bit Windows 10 or 11 with .NET Framework 4.8 or later. The interface is in Simplified Chinese. The star map requires DirectX 11, a Shader Model 5 GPU and driver, and the Microsoft Visual C++ x64 runtime. The Unreal Editor is not required. See [engine and component notices](ENGINE-NOTICES.md).

**Storage**　The installer is about 58 MiB. First launch verifies and extracts about 137 MiB to `%LOCALAPPDATA%\OrbitAtlas\UE5`. Allow extra space for temporary files. The study app requires the UE5 graphics runtime. The previous Shift and `--classic` shortcuts have been removed.

1. Run [OrbitAtlas-v1.4.5-Setup.exe](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.5/OrbitAtlas-v1.4.5-Setup.exe) and select 一键安装并启动. Use the default per-user folder `%LOCALAPPDATA%\Programs\OrbitAtlas`, type another writable path or select 浏览… to browse. The installer works offline.
2. The desktop shortcut is optional. To create it later, open 设置 → 创建桌面快捷方式. The installer also creates a Start menu entry.
3. Use 设置 → 检查新版本 for the latest stable GitHub release. Select 下载更新并重启 to download and restart. OrbitAtlas checks the source, size, SHA-256 digest and version before closing. The updated program starts from the same location. You may cancel the download.
4. Select 一键卸载 in the installed app’s settings and confirm. Alternatively, close the application and use the same button in Setup, the 卸载 OrbitAtlas shortcut in the installation folder or Windows Installed apps. Study data and unrelated files remain on the computer.

**Upgrading from v1.3.0 or earlier**　Close the previous version and run the new installer once. OrbitAtlas opens your existing local files. Subsequent versions support in-app updates.

**Restore**　Regular minimize keeps the taskbar button and renderer. Right-click the notification icon and select 最小化到托盘 to release UE5. Double-click the tray icon, shortcut or executable to reload the same view. Drafts are temporary and last only for the current session. Save important edits before choosing 完全退出 to exit.

**Portable edition**　Extract the [Windows ZIP](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.5/OrbitAtlas-v1.4.5-windows.zip) and run `OrbitAtlas.exe`. It can update in place in a writable folder. Its desktop shortcut points to that copy. To remove it, close the app and remove the portable files and their shortcut. Portable copies have no uninstall registration.

The Windows binaries are unsigned. Compare the PowerShell output of `Get-FileHash .\OrbitAtlas-v1.4.5-Setup.exe -Algorithm SHA256` with [SHA256SUMS.txt](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.5/SHA256SUMS.txt).

## Plan a subject with several books

1. Select 设为下一步 under 未学习 or 路线图 → 下一步推荐. Pick books or choose 仅设目标 to save just the goal.
2. Choose recommendations, existing books or the full catalog. Use 自定义书籍 for a personal title. Enter the page count for your edition, review topic coverage under 调整范围 and select 保存书单. Track courses measured in lessons separately in the catalog.
3. Use 立即开始 or start later with 开始学习. 管理书单 adds or removes books. Reusing a book keeps its existing progress. Dissolving a plan leaves the books intact.
4. Update books separately from 正在学习. **Overall progress equals total pages read divided by total pages in the plan.** 阅读进度 also offers quick page updates.

![Separate progress and time estimates](reading-plan.png)

### How long until I finish a book?

After two timestamped increases in page position, reading details show **days and hours remaining and an estimated local finish time**. Use 预览进度 in 更新进度 to preview a page change before saving.

- **Average pace** divides pages gained across the last eight advances, or fewer when available, by the elapsed hours. Breaks between updates count toward your usual pace.
- **Hours remaining** equal unread pages divided by average pace. The first book above advanced from page 190 to 250 in six hours, or 10 pages per hour. The remaining 350 pages should take 35 hours, shown as **1 天 11 小时** (1 day 11 hours).
- **Finish time** uses the last page change plus the unrounded estimate, shown to the local hour. The duration rounds up to whole hours, then splits them into days of 24 hours and hours. A positive duration under an hour shows 0 天 1 小时. A finished book shows 0 天 0 小时. An expired forecast prompts a page update without marking the book complete.
- **Corrections** to a page number that move it backwards, a change to the total page count or a restart begin a new series. Topic checks alone leave the pace unchanged. Books have individual forecasts and the plan keeps its overall page-based progress.

### Page estimates and manual checks

- **按页推算** estimates an endpoint for the k-th topic with `ceil(total pages × k / topic count)`. It divides the edition evenly in coverage order. Enter the real end page for any topic when you know it. Reaching that page completes the topic. The current interval receives partial progress.
- **手动勾选** lets you review all checks for nonsequential reading. In automatic mode, checking or clearing a box pins that result even on the final page. 恢复自动 clears those overrides and keeps the entered endpoints.
- **Credit** uses the highest valid progress across overlapping books. Page estimates supply reading evidence only. Optional whole-direction sync credits all 28 Android topics, 42 Probability and Statistics topics or 16 Distributed Systems topics after every book and its coverage are complete. Disable it to track only the individual topics.

## Start with Android development

In 计算机科学与人工智能 → 未学习, open the mobile track or search for Android. It covers Kotlin, components, Jetpack, persistence, sync, privacy, testing and release for Android.

**Build a small offline app.** Start in Android Studio, build an editable list with Kotlin and Jetpack Compose, then persist the entries with Room. Connect the app to a service. Test retries, denied permissions and rotation. Use a signed test build to check data retention after an upgrade. The direction links to [Android Basics with Compose](https://developer.android.com/courses/android-basics-compose/course) and the [Android offline-first guide](https://developer.android.com/topic/architecture/data-layer/offline-first).

The track and catalog share 12 recommendations. Here are examples for different goals.

| Learning goal | Reading | Source |
| --- | --- | --- |
| Learn in Chinese | Wang et al., *Android应用程序开发*, 5th ed. | [Tsinghua University Press](https://www.tup.tsinghua.edu.cn/booksCenter/book_11342501.html) |
| Practice with projects | Sills et al., *Android Programming: The Big Nerd Ranch Guide*, 5th ed. | [Publisher catalog](https://www.informit.com/store/android-programming-the-big-nerd-ranch-guide-9780137645633) |
| Learn with diagrams and exercises | Griffiths and Griffiths, *Head First Android Development*, 3rd ed. | [Boston University MET CS 683 past reading list](https://www.bu.edu/csmet/files/2022/08/MET_CS683-OL_Spring-2022_Mobile-Application-Developement.pdf#page=3) |
| Learn coroutines and Flow | Aigner et al., *Kotlin in Action*, 2nd ed. | [Manning](https://www.manning.com/books/kotlin-in-action-second-edition) |
| Build and test declarative screens | Künneth, *Android UI Development with Jetpack Compose*, 2nd ed. | [O’Reilly catalog](https://www.oreilly.com/library/view/android-ui-development/9781837634255/) |
| Handle duplicate requests and retries | Geewax, *API Design Patterns*, chapters 26 and 29 | [Manning](https://www.manning.com/books/api-design-patterns) |

- **Individual books**　Add one title from 教材详情 to track only its specific topics by default. Enter the page count for your edition and correct page estimates manually. Coverage is mapped by theme. Check the documentation for your tools and API versions.
- **Full Android track**　Save 记录整方向已学 or finish every book in a full-track plan with all covered topics confirmed. Whole-track sync is checked by default on these plans. Clear it for partial study. The 28 topics span seven sections of four each, covering projects and Kotlin, components and lifecycle, UI and Compose, architecture and storage, networking and offline sync, device access and privacy, and testing, performance and release.
- **Shared credit and corrections**　RPC, retries and idempotency use a single topic shared with Distributed Systems. Completing either direction credits only that topic in the other. It counts once. Missing prerequisites and self-tests keep their own status. Undoing completion preserves independent records and credit from the other direction. The earlier general mobile, desktop and cross-platform topic and saved book scopes remain independent.

## Start with Probability and Statistics

Open 概率与统计 in 数学 → 未学习, or find it in 知识点. It covers 42 topics in seven branches.

**Choosing a first book**　These six examples are drawn from the 24 recommended books. Enter the page count for your edition and check its scope in 教材详情.

| Goal | Suggested book | Course or publisher |
| --- | --- | --- |
| Start in Chinese | 盛骤、谢式千、潘承毅《概率论与数理统计》（第五版） | [Higher Education Press](https://xuanshu.hep.com.cn/front/book/findBookDetails?bookId=5c9a64e9f18f967ee7f3805c) |
| Develop probability intuition | Blitzstein & Hwang, *Introduction to Probability* | [Harvard Stat 110](https://stat110.hsites.harvard.edu/) |
| Study applied probability | Bertsekas & Tsitsiklis, *Introduction to Probability* | [MIT 6.041](https://ocw.mit.edu/courses/6-041-probabilistic-systems-analysis-and-applied-probability-spring-2006/pages/syllabus/) |
| Connect probability and inference | DeGroot & Schervish, *Probability and Statistics* | [MIT 14.30 recommended reading](https://ocw.mit.edu/courses/14-30-introduction-to-statistical-method-in-economics-spring-2006/pages/readings/) |
| Survey statistical methods | Wasserman, *All of Statistics* | [CMU 36-705](https://stat.cmu.edu/~larry/%3Dstat705/syllabus.pdf#page=1) |
| Deepen inference skills | Casella & Berger, *Statistical Inference* | [CMU 36-700](https://www.stat.cmu.edu/~vventura/class/f19-700/syllabus.pdf#page=1) |

- **Partial study** · A standalone book starts with its own topics. A branch can also have its own reading plan. A whole-direction plan enables full sync by default. Clear the checkbox if you only want credit for the selected books. The picker shows how many distinct topics those books cover.
- **Full completion** · Save 记录整方向已学, or finish every book and all covered topics with whole-direction sync enabled. Each of the seven branches then shows all six topics as learned. One new overview links the original 42 topics, preserving their IDs and prior records.
- **Corrections** · Inherited progress counts as reading evidence. It creates no test results. Reversing completion or deleting the direction record preserves independent records and self-tests. Routes, recommendations, assessments and enabled cross-subject links refresh. Outside prerequisites and personal additions keep their own progress.

## Start with distributed systems

Open 计算机科学与人工智能 → 未学习 → 分布式系统 to explore 16 topics across four sections or choose a book for your goal.

### Pick a starting resource

| Task | Reading or activity | Source |
| --- | --- | --- |
| Get an overview | van Steen and Tanenbaum, *Distributed Systems*, 4th edition | [Author site and personal digital copy](https://www.distributed-systems.net/index.php/books/ds4/) |
| Study communication, naming and replication | Coulouris et al., *Distributed Systems: Concepts and Design*, 4th edition | [Past CMU 15-440 reading list](https://www.cs.cmu.edu/~440/applications/syllabus.html) |
| Compare partitioning, replication and transactions | Kleppmann, *Designing Data-Intensive Applications*, searchable as `DDIA` | [Cambridge course materials](https://www.cl.cam.ac.uk/teaching/2425/ConcDisSys/materials.html) |
| Implement MapReduce, Raft and a key-value service | MIT 6.5840 readings and labs, tracked as course units | [MIT course schedule](https://pdos.csail.mit.edu/6.824/schedule.html) |
| Prove election and consensus properties | Lynch, *Distributed Algorithms* | [Primary MIT 6.852J text](https://ocw.mit.edu/courses/6-852j-distributed-algorithms-fall-2009/pages/readings/) |
| Explore alternative models | Attiya and Welch, *Distributed Computing: Fundamentals, Simulations, and Advanced Topics* | [MIT 6.852J reference](https://ocw.mit.edu/courses/6-852j-distributed-algorithms-fall-2009/pages/readings/) |

### Choose the scope of completion

- **Whole direction**　Save 记录整方向已学 or complete an entry linked to the Distributed Systems parent. All 16 topics across four sections receive completion credit. Missing prerequisites and related applications such as cloud platforms and model training keep their own status.
- **Individual topics**　Books added through a plan cover individual topics. The plan controls completion of the whole direction. A standalone *Distributed Systems* entry from the catalog includes the direction by default. Select 仅记录单项 to limit it to individual topics. Reused books retain their confirmed scope.
- **Corrections**　Inherited completion supplies reading evidence. Reversing completion keeps individual records and tests in place. Ordinary branches track the actual topics linked to each book.

### Act on a recommendation

Scroll down in 未学习 for suggested next steps. 下一步推荐 lets you change the rating display, inspect prerequisites and books, edit weights or choose a goal.

## Choose a textbook for your next topic

All **1,068 built-in topics** have reading recommendations. The [offline catalog](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.5/src/textbooks.txt) contains 359 textbooks, monographs and specialist readings with 1,626 topic links. Computing has 171 titles, mathematics 152 and physics 133. The counts overlap because one book may serve several subjects.

1. Open 知识点 (topics) or 路线图 → 下一步推荐 (next steps). Independent scores, normalized shares and personal goals show suggested reading. The recommendation explanation includes a book for the first missing prerequisite. SVG exports include the title and authors.
2. Open 教材库 from any shelf. Search by title, author, university, course code or topic. Try `MIT 6.006`, `CMU` or `CLRS`. 教材详情 lists the authors, difficulty, source, covered topics and related topics in other subjects.
3. Add the book to the planned, active or completed shelf. Enter the page count for your edition when you start reading. Use 选择知识点 to adjust its scope. Selecting the same catalog title again in one subject opens the existing record.
4. Confirm the topics in 正在学习 → 更新进度 → 终页与手动勾选. Saving refreshes routes, recommendations, skill estimates and enabled cross-subject links. Problem solving and research skills require separate evidence.

For example, *Introduction to Algorithms* covers eight computing topics. In manual mode at 50% page progress, checking off graph algorithms and network flows alone gives reading credit to that one topic. Edition coverage can vary.

![Catalog and book selection](textbooks.png)

**Sources**　The selection draws from 20 universities in the [QS 2027 global top 100](https://www.topuniversities.com/student-info/choosing-university/worlds-top-100-universities) and a Boston University Android course. The [source index](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.5/src/book-sources.txt) links 76 entries to course materials, including [MIT 6.006](https://ocw.mit.edu/courses/6-006-introduction-to-algorithms-fall-2011/pages/readings/), [CMU 15-213](https://www.cs.cmu.edu/~213/textbook.html), [MIT 18.06](https://ocw.mit.edu/courses/18-06-linear-algebra-spring-2010/pages/syllabus/) and [MIT 8.04](https://ocw.mit.edu/courses/8-04-quantum-physics-i-spring-2016/pages/syllabus/). These include past syllabi and optional readings. A listing does not imply current adoption or endorsement. Other references link to author or publisher pages or a WorldCat search. OrbitAtlas maps themes to topics. Research-level recommendations provide background for independent verification.

The app includes bibliographic metadata. It does not distribute textbook files. New preprints and custom topics receive background suggestions from prerequisites, related branches or a research methods book. Reading a background text does not complete a preprint. Opening a source is optional. WorldCat searches use only public book titles and authors.

## Start with Physics

Open 物理学 → 正在学习, add *Quantum Mechanics* and review the suggested topics. Keep only what you actually studied. Set 量子纠错与稳定子 as a goal to see which quantum channels and entanglement concepts you still need. Mathematics can then recommend relevant coding theory.

The [384 physics tasks](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.5/src/physics.txt) cover mechanics and continua, electromagnetism and optics, thermodynamics and statistical physics, quantum and atomic physics, condensed matter and materials, field theory and particle and nuclear physics, gravity and astrophysics, and experimental and computational physics. Each dimension contains eight branches and 48 topics. Open 来源与评分口径 → 查看物理学分支索引 to jump to a branch.

## Cross-subject progress

In a legacy record that shares overall book progress, suppose you have read 192 of 320 pages of a linear algebra book in Mathematics and linked it to six topics covering matrices, vector spaces, determinants, eigenvalues, inner products and spectral decomposition. Computing shows **60% progress** for Vector Spaces and Matrix Decomposition. All six topics must be complete to finish the combined topic. Physics uses four of the six topics for its own linear algebra requirement. Supervised learning still requires other prerequisites, including statistics.

![Local sharing by source, destination and status](cross-subject.png)

1. Link a book, course or project to the topics you actually studied. Saving changes updates related progress, routes, ratings and skill estimates. Existing topic links work after upgrading.
2. In 跨学科同步, choose 只看接收 to filter by destination subject. The overview counts links. A topic may have several sources.
3. 贡献详情 shows sources, coverage, evidence and familiarity. Inspect records on either end and disable or restore a link.
4. Search by topic and filter by source, destination, type and status. 返回 returns to your results.
5. Open 添加关联 to connect two subjects, including your own. By default the left topic supports the right one. Only choose 同一知识 for comparable learning tasks. The picker excludes research feed entries.
6. Set 监督学习与泛化 as a goal in 路线图 → 下一步推荐. Check Mathematics for useful foundations. Choose 依据 on a recommendation to inspect its factors.

There are **790 linked pairs**. [Computing and mathematics](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.5/src/bridges.txt) share 316 pairs. The [physics table](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.5/src/physics-links.txt) covers 194 physics topics, with 342 links to mathematics and 132 to computing. The interface groups them by recipient and direction. Only original records from a direct source can contribute. A third subject cannot relay the same credit back.

| Relationship | How it affects learning |
| --- | --- |
| Equivalent | The higher progress wins. Completing either side completes the other. The receiving route still checks all its own prerequisites. |
| Combined coverage | The detailed topics contribute equally, with missing items worth zero. In reverse, a broad overview can give each detail up to 50% progress and cannot complete it. |
| Helpful foundation | Influences recommendations only. Studying mathematics alone earns no completion or skill points for machine learning. |

## Get started

1. Open OrbitAtlas from the Start menu, its desktop shortcut or an extracted portable folder.
2. Switch subjects at the top or create one under 模板库. Add an entry from 正在学习, 未学习 or 已学习. Select 按名称建议 and check which topics apply.
3. 路线图 arranges prerequisites from left to right. Click a group to drill down. 逐项展开, 全部连线 and 知识点定位 control detail, connections and search.
4. 下一步推荐 defaults to independent ratings. Switch to 归一化百分比 for normalized shares. Set a goal to compare the two ratings, then choose 依据 to inspect prerequisites and the first step.
5. In 思维导图, explore a subject, a dimension and its branches. 返回 moves back one step and 适应 fits the graph to the view.
6. Knowledge Points, the sixth subject module, includes planned, active and completed topics. Filter by area and study stage, sort difficulty in either direction or sort by prerequisite depth. The filtered list can be exported.
7. Go to 能力评估 → 维度明细与能力自测 to open charts. 自测记录 and 到期复习 cover practice entries, corrections and reviews.

Pause animation at the upper right. OrbitAtlas remembers the setting locally.

## Start with Mathematics

Select 数学 in the template library. Its eight dimensions cover foundations and logic, algebra and representation theory, number theory and arithmetic geometry, analysis and differential equations, geometry and topology, probability and statistics, discrete mathematics and optimization, and computational and applied mathematics. The branch index under 来源与评分口径 opens the corresponding mind map.

Try adding *Linear Algebra* to the active shelf. Review the suggested topics and keep only the chapters you studied. Open the algebra and representation theory axis to compare linear algebra, group theory and field theory. Set Galois correspondence as a goal to see which prerequisites you still need, including splitting fields and quotient groups.

## Horizontal routes and completion

Drag with the left or middle button on routes and mind maps. Scroll to zoom, click a node for details or select 适应 to see the full graph.

UE5 handles panning and zooming locally. It draws visible nodes and edges. Gold indicates a gap, cyan a continuous completed path, and dashed lines a helpful connection.

The first column holds topics with no required prerequisites. Each subsequent topic sits one column beyond its deepest required parent. Solid lines show requirements and dashed lines show helpful links, including links between parallel fields. The overview highlights representative connections between neighboring columns and within a layer. Hover or focus a group to reveal its enabled connections, then open it to inspect the actual topics.

A node lights up once it and all of its required ancestors have been completed. In A → B → C → D, completing A, B and D illuminates A → B. Once C is finished, the beam reaches D. A join needs every required input. Other branches can light up independently. Overview cards count connected topics within each group. The pulsing cyan links become steady when Windows interface animations are disabled. Export the displayed route or the complete topic-level graph to SVG.

## Curriculum stages and research updates

Each dimension in all three subjects covers all four stages. Every topic has a task to check understanding. Postdoctoral tasks emphasize independent replication and the limits of a result. Stage, difficulty and prerequisite assignments are study guidance developed for this app. They do not certify academic qualifications.

- Computing draws on [CS2023](https://csed.acm.org/), [CMU doctoral research areas](https://www.cs.cmu.edu/education/phd/) and [Stanford CS336](https://cs336.stanford.edu/).
- Mathematics draws on [MSC2020](https://msc2020.org/), [MIT Course 18](https://math.mit.edu/academics/undergrad/major/course18/index.html) and [MIT mathematics doctoral qualifying exams](https://math.mit.edu/academics/grad/phd/timeline/quals.html).
- Physics draws on the [MIT physics major](https://physics.mit.edu/academic-programs/undergrads/major/), [doctoral guidelines](https://physics.mit.edu/academic-programs/graduate-students/doctoral-guidelines/) and [AAPT laboratory curriculum recommendations](https://www.aapt.org/Resources/upload/LabGuidlinesDocument_EBendorsed_nov10.pdf).

OrbitAtlas checks all three arXiv caches at startup and every 15 minutes while running. Manually refresh the current subject in Knowledge Points → Research Reading. Each feed keeps up to six recent papers per [primary category](https://arxiv.org/category_taxonomy), deduplicates arXiv IDs and prefers newer versions.

- Computing covers algorithms, architecture, distributed computing, programming languages, databases, machine learning, logic and human-computer interaction.
- Mathematics covers logic, representation theory, number theory, classical analysis and ODEs, differential geometry, probability, combinatorics and numerical analysis.
- Physics covers classical physics, optics, statistical mechanics, quantum physics, strongly correlated electrons, high energy theory, general relativity and quantum cosmology, and computational physics.

Updates follow [arXiv announcement batches](https://info.arxiv.org/help/rss.html). Each preprint becomes a research-reading topic in the map, route, recommendations and assessment, with a date, link, prerequisites and a verification task. L5 describes the task's difficulty. Check claims against the cited preprint and subsequent publications.

## Reading records

Both active and archived books accept page updates. Standalone custom records may archive selected chapters. Reducing a finished volume’s page count reopens its plan. Existing records retain their old behavior until you change the tracking mode in 更新进度.

Changes to textbook checks, page, total, unit or shelf are timestamped. Each history entry preserves the page count, total and status at that time. Dates are stored in UTC and displayed in local time. Legacy records keep their original page counts. Their timestamp history starts with the next change.

## How directions are ranked

**Independent ratings** are the default. Each direction receives a score from 0 to 100%, with 100% indicating the highest priority. Changing only the number of displayed candidates leaves individual scores unchanged. A single remaining direction can have a rating of 63.2% and a normalized share of 100.0%.

**Normalized shares** retain the previous calculation. Each weight is `exp(fit / 16)` divided by the sum of weights in the group. Largest-remainder rounding gives exactly 100.0% for each column. Switching modes keeps the candidates, order and goal intact. Both views export to SVG. Neither measure estimates the probability of success.

### Subject weights and study pace

Open 路线图 → 下一步推荐 → 调整权重. Enter seven integer percentages totaling 100%. Save or restore defaults separately in each subject. These preferences leave ability scores, book progress and prerequisite gates intact. Open 计算依据 for the active pace and factor contributions.

| Default weights | CS and AI | Mathematics | Physics | Custom |
| --- | ---: | ---: | ---: | ---: |
| Prerequisite readiness | 22% | 34% | 27% | 26% |
| Difficulty fit | 13% | 17% | 14% | 16% |
| Continuity | 20% | 10% | 14% | 14% |
| Related learning | 12% | 9% | 11% | 14% |
| Path compactness | 10% | 17% | 10% | 12% |
| Helpful background | 8% | 7% | 16% | 8% |
| Downstream value | 15% | 6% | 8% | 10% |

- **Computing** favors ongoing projects, recent coding practice and topics that unlock several directions. The baseline activity half-life is 14 days.
- **Mathematics** puts more weight on proof dependencies and weaker prerequisites, with smaller difficulty steps and a 42-day half-life.
- **Physics** connects derivation, computation and observation. For multiple supporting topics, it uses 65% of average familiarity and 35% of the weakest value. The baseline is 28 days.
- **Custom subjects** start with general weights and a 30-day half-life.

Each subject uses up to 13 distinct local days with progress or self-tests. After five days of activity, the baseline half-life is multiplied by `√(median gap / 3 days)`, bounded to 0.75–1.5 times the baseline and rounded to whole days. Existing records contribute 10% of continuity. Recent activity contributes 30%, 15%, 25% or 20% in table order, and current progress supplies the rest. These are heuristic settings without empirical calibration against learning outcomes.

The three curricula contain 662, 805 and 690 required links and 239, 339 and 413 helpful links respectively. The weakest direct requirement contributes 25%, 45%, 35% or 30% to readiness in table order. The full chain supplies the rest. Difficulty fit considers nearby and same-area learning. With relevant experience, the suggested level rises by 0.60, 0.30, 0.45 or 0.50. Related learning combines neighbors (70%) and same-branch familiarity (30%). Compactness uses graph distance and the number of outstanding prerequisites.

Shared ancestors count once, weighted by inverse shortest prerequisite distance. Completed paths get a completion factor of 1, while gaps use 0.6 times progress. Readiness credit is the completion factor times `0.55 + 0.45 × evidence`. Topics without requirements start fully ready. Familiarity combines 45% progress and 55% assessed evidence. Each unfinished direct successor contributes `1 / (1 + other missing requirements)`. For total u, downstream value is `u / (u + 3)`.

For each linked foundation, familiarity combines 45% original progress and 55% uncalibrated evidence. The mean familiarity fills that fraction of half the remaining helpful-background score. A topic supporting another subject’s goal earns `35% / (1 + prerequisite distance)` of the remaining unlock score. The strongest goal applies. When space permits, the board keeps one actionable step toward a linked goal. The seven factor weights stay fixed.

With a chosen goal, the baseline factors contribute 76% and graph affinity to the goal contributes 24%. A missing requirement multiplies the fit score by `0.48 + 0.27 × readiness` and caps it at 56. The panel identifies the missing prerequisites and a feasible starting topic. For an Android, Distributed Systems or Probability and Statistics goal, member topics receive the same 0.7 affinity as helpful topics. The board reserves a place for an actionable child when one is available.

The board prioritizes actionable directions across fields and keeps the selected goal and its first reachable step. Open 目标依据 to browse missing prerequisites by layer and jump to the starting topic. Each card also shows its individual factor contributions on request.

## Assessment

**[GPT-6.3 Astra](https://deploymentsafety.openai.com/gpt-6-3-astra/agentic-safe-completions) is the reference for 100 points.** Scores are estimated locally. The app sends no questions to a model. For manual calibration, use identical questions, time limits, tools and grading rules. Only covered topics receive `min(1, learner score / GPT-6.3 Astra score)`. The reference score must be positive. GPT-6.2 Astra results from v1.1.0 and earlier remain visible in 校准历史. You can reuse the topic selection and enter new scores. Until then, study records and self-tests determine the estimate.

Search for a topic in 能力评估 → 维度明细与能力自测 → 维度明细. Filter by book gains, prerequisite discounts, self-tests or calibration. Select 评分细节 to see reading evidence, multi-book gains, difficulty weighting, prerequisite discounts and practice evidence.

![Overall and per-dimension scores after finishing Pro Git](assessment.png)

### Study evidence and complementary books

Each record contributes progress times an evidence factor times a completion factor. Reading, recall, exercises and project verification carry 0.28, 0.43, 0.62 and 0.78. Incomplete work receives a factor of 0.65 even when archived. Page estimates grant reading credit and manual selections take precedence. A plan, a course or inherited credit from a completed direction cannot count as an extra book.

Start with the strongest record `B`. Group catalog copies by original title and author and personal books by normalized title. An anonymous copy of a catalog title merges with the strongest matching book. Different authors of the same title remain distinct. Keep only the best positive contribution per book on this topic. For the contributions `bᵢ` of the remaining books after excluding the strongest book, the prior is `B + 0.18 × (1 − B) × [1 − ∏(1 − bᵢ)]`. Equally strong additional books give diminishing returns. Reading alone is bounded by 0.4096.

Cross-subject transfer uses 80% of the direct source estimate from local study and practice. Bundles use the mean. Reverse overviews receive another 50% discount. The higher of local and transferred evidence becomes the prior for local practice. Only the receiving curriculum applies its prerequisite adjustment. Test counts, review dates, calibrations and secondhand credits stay out of transfers.

### Practice and review

Group each topic’s tests by local date and use the latest five practice days. Multiply successes for recall, independent problems and transfer tasks by 0.55, 0.80 and 0.95 respectively and divide their sum by that day’s total attempts. Combine up to ten attempts per day with four units of weight for the prior. Tests leave page counts, shelves and route completion unchanged.

Below 70% accuracy on the latest test day, review the next day. At least five attempts and 85% accuracy on each of the last two practice days extend the interval to 21 days. Otherwise it is seven days.

### Required prerequisites and difficulty

Each gap equals one minus the greater of progress and mastery before prerequisite adjustments. Halve the impact for every additional edge beyond a direct prerequisite. Let `G` be the largest gap over all paths and `A` the mean direct gap. Multiply estimated mastery by `1 − 0.24 × (0.6G + 0.4A)`. A shared ancestor contributes through its strongest path only. Optional links incur no penalty. Filling or reopening a gap recomputes the estimate without rewriting completion. A manual benchmark still overrides the estimate on its scope.

For level `L` from 1 to 5, longest prerequisite depth `d` and direct prerequisites beyond the first `b`, the weight is `3^((L−1)/4) × (1 + 0.15d/(d+3) + 0.10b/(b+2))`. Each branch and dimension includes all its topics, with zero for missing evidence.

**Reading points**　Each book contributes its saved fraction of pages read. A half-finished book counts as 0.5. Only the highest progress of duplicate titles by the same author counts. Plan headers, courses and evidence transferred from another subject contribute no additional books. For a total of n equivalent books, reading points are `R = 30n/(2+n)`. The first three complete books bring the reading component to 10, 15 and 18 points respectively. It approaches 30 with continued reading.

**Knowledge and overall points**　Each topic, branch and dimension draws on the underlying evidence once. A dimension with weighted mean evidence x scores `100 × x^0.35`. Let A be the equally weighted mean of dimension scores. Knowledge points are `(100−R) × A / 100`. The overall score adds the two components at full precision. For *Pro Git*, this gives 10 reading points and about 1.2 knowledge points.

This is a heuristic measure of study progress. Unlinked books leave dimension scores and topic completion unchanged. Reading volume alone cannot earn a perfect score.

**Overflow handling**　Current evidence stays within 0–1. If a future raw score exceeds 100, take the highest raw topic score or record-based estimate P in that subject. Multiply its scores by 100/P. For instance, a peak of 120 would scale scores of 120 and 60 to 100 and 50. Other subjects keep their existing scale.

The change preserves records, shared evidence and recommendation rankings.

### Self-test accuracy and coverage

The app computes [Wilson intervals for accuracy](https://www.itl.nist.gov/div898/handbook/prc/section2/prc241.htm) separately for each practice mode. Above ten daily attempts, successes and trials in every mode are scaled by the same fraction. The 95% limits are approximate with these capped counts. Repeated questions, varying difficulty and self-grading can affect interpretation.

Coverage is the share of topic weight using local tests, excluding calibrated topics. The overview averages dimension coverage equally. Statistical estimates of accuracy are available only in individual topic details.

The design draws on meta-analyses of [retrieval practice](https://pubmed.ncbi.nlm.nih.gov/25150680/) and [distributed practice](https://pubmed.ncbi.nlm.nih.gov/16719566/). Users check their own results. Weights, review intervals and score compression are heuristics that have yet to be calibrated against learning outcomes.

### Exploring the charts

Subject, branch and subgroup charts have **at most eight axes**. One or two items use bars on the same scale. Above eight branches, the app first groups related topics, then splits larger sets into balanced groups in catalog order as many times as needed. This also applies to frontier readings, custom subjects and future branches. For custom groups, use names such as “Graphics / Modeling” and “Graphics / Rendering” to keep related branches together when grouping is needed.

Under **能力评估 → 维度明细** (Assessment → Dimension details), each third-level chart has a shortcut and a score under its parent dimension. The example uses sample records and one frontier reading. Software and Information Systems shows six axes for its 17 branches.

![Drilling down through grouped skills](assessment-groups.png)

For example, choose 查看第三级 next to Android 开发 to inspect its subchart.

Each group uses the weighted evidence of its topics. The dimension and overall scoring rules stay the same. Shared topics count only in their original branch. 导出分支图 exports the selected dimension’s overview, subcharts and branch details in a single SVG.

## Local storage and updates

For backward compatibility, books, notes, progress history, goals, self-tests and assessments remain under `%LOCALAPPDATA%\SCIpower`. Each subsequent save retains the previous XML version as a `.bak` file. Charts are exported to the `OrbitAtlas图表` folder in Windows Pictures. To move records to another computer, exit the app and copy the entire study-data directory.

Computing keeps its original `library.xml`. Mathematics and Physics create `mathematics.xml` and `physics.xml` on first save. Each subject stores its own weights. Custom subjects keep their `subject-*.xml` files. Existing custom subjects named 数学, 物理 or 物理学 carry the 自定义 suffix and retain their own records. Use the top bar or 模板库 to switch subjects.

Sharing settings, disabled directions and manual links are stored in `cross-subject.xml` as needed. Sync runs between subjects on this computer. Editing or removing an original record recalculates its contributions. Pausing or unlinking keeps your books, page history, notes and practice logs intact.

Use v1.3.5 or later to edit a library with reading plans. Saving in older versions drops plan links and page settings they cannot read.

The three feeds use `frontier.xml`, `mathematics-frontier.xml` and `physics-frontier.xml`. Offline sessions use the last successful result. A paper linked to a record, goal, custom topic, self-test or calibration is also preserved in the local study file. Feed requests use fixed public URLs and carry no learning records. The manual software update check requests public release metadata from this project's GitHub Releases API. The app downloads a package only when you request the update. Update requests do not include study records.

## Build and package

On Windows x64, install UE 5.7 (this release uses 5.7.4), Visual Studio 2022 C++ tools and the Windows SDK. The build locates the engine via the registry or the `UE_57_ROOT` environment variable pointing to UE_5.7. The host and installer use the .NET Framework compiler included with Windows.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

On a Windows desktop run `.\test.ps1 -Desktop -Unreal` to exercise storage, conflict protection, shared evidence, exports, output from 960 × 540 through 4K, small text ink height, fullscreen transitions, editor reflow, rating modes and chart navigation. Run `.\test.ps1 -Resources` separately to sample the combined working set, private bytes and CPU time on a temporary bookshelf and check tray restore with an unsaved page edit. Packaging verifies the engine payload, notices and the 64 MiB installer limit used by older updaters.

Outputs are written to `dist`. Packaging reads the executable's version, requires the corresponding bilingual release notes and produces a standalone installer, a portable ZIP and SHA-256 checksums for both.

The built-in curriculum uses a December 2026 baseline and supports local additions. [CC2020](https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf) · [CS2023](https://csed.acm.org/knowledge-areas/) · [AAAI research areas](https://aaai.org/conference/aaai/aaai-27/areas-and-topics/) · [Stanford CS336](https://cs336.stanford.edu/) · [Stanford CS329Z](https://cs329z.stanford.edu/)
