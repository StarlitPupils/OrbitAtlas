# OrbitAtlas

[中文版](README.md) · [Windows installer](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.0/OrbitAtlas-v1.4.0-Setup.exe) · [Portable edition and checksums](https://github.com/StarlitPupils/OrbitAtlas/releases/latest) · [v1.4.0 release notes](releases/v1.4.0.md)

OrbitAtlas is a Windows study planner with a Chinese interface. Track reading and practice, find missing prerequisites, and use skill charts to decide what to study next. **Cross-subject progress works offline. Your study records stay on your computer.**

The three built-in subjects cover 1,068 offline topics in 185 branches. Each has completed, planned and active shelves, a roadmap, an assessment view and a topic catalog. You can also create subjects of your own.

| Subject | Dimensions | Branches | Offline topics | Undergraduate | Master's | Doctoral | Postdoctoral |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Computer Science and Artificial Intelligence | 8 | 63 | 341 | 155 | 130 | 40 | 16 |
| Mathematics | 8 | 58 | 343 | 119 | 146 | 50 | 28 |
| Physics | 8 | 64 | 384 | 132 | 131 | 93 | 28 |

![Computer science and AI star map with a suggested next step and textbook](orbitatlas-ue.png)

## v1.4.0 · Interactive star maps and local AI guidance

- **Explore a subject.** Drag the model to rotate it, scroll to zoom and select a dimension to see a study recommendation. Computing uses a neural mesh, [mathematics](orbitatlas-math.png) a trefoil knot and [physics](orbitatlas-physics.png) a set of atomic orbits. Press Space to pause motion.
- **Find a starting point.** Press F1 for [AI 导学](orbitatlas-guide.png). Try 我想学分布式系统，应该先学什么？ to find the prerequisites for distributed systems. Choose a result to see a task and textbook, then use 加入计划 to select books. The two shortcuts suggest what to study next or review weak topics.
- **Track reading.** Press F2 to open [阅读进度](reading-plan.png). Select a book, enter the current page and press Enter or 保存页码. Completed books move to 已学习.
- **Check your progress.** Select a dimension in 能力评估 to see its score and advice. Esc returns to the star map.

The guide uses a local multinomial Naive Bayes classifier to identify the subject area. It retrieves topics and books from the current curriculum and uses prerequisites and progress to rank suggestions. Percentages indicate study suitability. The guide is designed for curriculum queries and has no general-purpose generative chat. Questions and study records stay on this PC.

UE5 powers the star map, reading view, guidance and assessment overview. Select 打开完整工作台 to use the WPF workbench for detailed editing, reading lists, topic overrides, roadmaps, nested charts and cross-subject sync. Both interfaces use the same local files. Select 学科星图 in the sidebar to return.

### Full workbench

[Subject templates](subjects.png) and the workbench examples below use sample data. Some screenshots show earlier versions.

**Subject illustrations**　Click a scene in the template library or a subject header to enlarge it. Press Esc or select 返回 to return to your work.

- [Computer science and AI](computing-scene.png) · A robot looks up at the Milky Way. A constellation takes shape and reappears in the mesh of its head. Look for the light circling a small black hole in the distance.
- [Mathematics](math-scene.png) · Count the turns as a light follows the single edge of a Möbius strip. Euler’s identity, the Basel sum, a Lissajous curve and a rotating pentagram frame the strip.
- [Physics](physics-scene.png) · Three lights travel in tilted orbits around a glowing core against a spiral galaxy. The scene draws on imagery of atoms and stars. The paths and scales are illustrative.

## Install, update and uninstall

Use 64-bit Windows 10 or 11 with .NET Framework 4.8 or later. The interface is in Simplified Chinese. The star map requires DirectX 11, a Shader Model 5 GPU and driver, and the Microsoft Visual C++ x64 runtime. The Unreal Editor is not required. See [engine and component notices](ENGINE-NOTICES.md).

**Disk space and compatibility.** The installer is about 59 MiB. First launch verifies and extracts about 137 MiB to `%LOCALAPPDATA%\OrbitAtlas\UE5`. Allow extra space for extraction. If the engine cannot start, the workbench remains available. Hold Shift at startup or run `OrbitAtlas.exe --classic` to open it directly.

1. Run [OrbitAtlas-v1.4.0-Setup.exe](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.0/OrbitAtlas-v1.4.0-Setup.exe) and select 一键安装并启动. Use the default per-user folder `%LOCALAPPDATA%\Programs\OrbitAtlas`, type another writable path or select 浏览… to browse. The installer works offline.
2. The desktop shortcut is optional. To create it later, open 设置 → 创建桌面快捷方式. The installer also creates a Start menu entry.
3. Use 设置 → 检查新版本 for the latest stable GitHub release. Select 下载更新并重启 to download and restart. OrbitAtlas checks the source, size, SHA-256 digest and version before closing. The updated program starts from the same location. You may cancel the download.
4. Select 一键卸载 in the installed app’s settings and confirm. Alternatively, close the application and use the same button in Setup, the 卸载 OrbitAtlas shortcut in the installation folder or Windows Installed apps. Study data and unrelated files remain on the computer.

**Upgrading from v1.3.0 or earlier**　Close the previous version and run the new installer once. OrbitAtlas opens your existing local files. Subsequent versions support in-app updates.

**Returning to the app**　Normal minimize keeps the taskbar button. Right-click the OrbitAtlas notification icon to hide the app in the tray (最小化到托盘) or quit (完全退出). Double-clicking the tray icon, shortcut or executable restores the existing window and any open editor.

**Portable edition**　Extract the [Windows ZIP](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.0/OrbitAtlas-v1.4.0-windows.zip) and run `OrbitAtlas.exe`. It can update in place in a writable folder. Its desktop shortcut points to that copy. To remove it, close the app and remove the portable files and their shortcut. Portable copies have no uninstall registration.

The Windows binaries are unsigned. Compare the PowerShell output of `Get-FileHash .\OrbitAtlas-v1.4.0-Setup.exe -Algorithm SHA256` with [SHA256SUMS.txt](https://github.com/StarlitPupils/OrbitAtlas/releases/download/v1.4.0/SHA256SUMS.txt).

## Plan a subject with several books

1. Select 设为下一步 under 未学习 to set a goal and pick books together. Choose 仅设目标 to set just the goal, or 新建书单 to search for a topic. On an old **Distributed Systems 0 / 1 page** card, select 选择书籍 to keep the plan and notes.
2. Choose recommendations, existing books or the full catalog. Use 自定义书籍 for a personal title. Enter the page count for your edition, review topic coverage under 调整范围 and select 保存书单. Track courses measured in lessons separately in the catalog.
3. Select 开始学习 to start the list or 开始本书 to begin one volume. 管理书单 lets you add and remove books. Reusing a book shares its progress. Removing it from a list or dissolving the list keeps its record.
4. Update each book in 正在学习. **Overall progress = pages read across the list ÷ total pages across the list**, including completed and unstarted books. SVG exports include the total and individual volumes.

![Reading estimates for two distributed systems books show 1 day 11 hours and 1 day 20 hours.](reading-plan.png)

### How long until I finish a book?

Once a book has two page records at different times with an increase in page number, the reading view shows **days and hours remaining and the projected local finish time**. Existing records count. In the full workbench, enter a page number to preview the forecast. Saving updates the shelf, textbook details and subsequent SVG exports.

- **Average pace** divides pages gained across the last eight advances, or fewer when available, by the elapsed hours. Breaks between updates count toward your usual pace.
- **Hours remaining** equal unread pages divided by average pace. The first book above advanced from page 190 to 250 in six hours, or 10 pages per hour. The remaining 350 pages should take 35 hours, shown as **1 天 11 小时** (1 day 11 hours).
- **Finish time** uses the last page change plus the unrounded estimate, shown to the local hour. The duration rounds up to whole hours, then splits them into days of 24 hours and hours. A positive duration under an hour shows 0 天 1 小时. A finished book shows 0 天 0 小时. An expired forecast prompts a page update without marking the book complete.
- **Corrections** to a page number that move it backwards, a change to the total page count or a restart begin a new series. Topic checks alone leave the pace unchanged. Books have individual forecasts and the plan keeps its overall page-based progress.

### Page estimates and manual checks

- **按页推算** estimates an endpoint for the k-th topic with `ceil(total pages × k / topic count)`. It divides the edition evenly in coverage order. Enter the real end page for any topic when you know it. Reaching that page completes the topic. The current interval receives partial progress.
- **手动勾选** lets you review all checks for nonsequential reading. In automatic mode, checking or clearing a box pins that result even on the final page. 恢复自动 clears those overrides and keeps the entered endpoints.
- **Credit** uses the highest valid progress across overlapping books. Page estimates supply reading evidence only. Optional whole-direction sync credits all 28 Android topics, 42 Probability and Statistics topics or 16 Distributed Systems topics after every book and its coverage are complete. Disable it to track only the individual topics.

![Per-edition page boundaries and manual overrides](topic-progress.png)

## Start with Android development

Open 计算机科学与人工智能 → 未学习 → 移动应用开发 ↗. You can also search for `Android`, `安卓开发`, `移动应用开发` or `Android App Development` in the direction browser, plan picker, book library, topic catalog or mind map. Select 设为下一步 to use Android as your recommendation goal and choose books, or save just the goal.

![Android sections with sample progress](android-development.png)

**Build a small offline app.** Start in Android Studio, build an editable list with Kotlin and Jetpack Compose, then persist the entries with Room. Connect the app to a service. Test retries, denied permissions and rotation. Use a signed test build to check data retention after an upgrade. The direction links to [Android Basics with Compose](https://developer.android.com/courses/android-basics-compose/course) and the [Android offline-first guide](https://developer.android.com/topic/architecture/data-layer/offline-first).

The direction, library and full-track picker share the same [12 recommended books](android-books.png). Filter by section in the direction view. Here are six starting points.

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

Open 数学 → 未学习 → 概率与统计 ↗. Search for `Probability and Statistics`, `概率统计` or `概率论与数理统计` in the direction browser, plan picker, topic catalog, textbook library or mind map. Select a branch to see its six topics and tasks, or use the filter above the reading list to narrow the books by branch.

![The seven branches with sample reading progress](probability-statistics.png)

**Choosing a first book**　These six examples are drawn from the 24 recommended books. Enter the page count for your edition and check its scope in 教材详情.

| Goal | Suggested book | Course or publisher |
| --- | --- | --- |
| Start in Chinese | 盛骤、谢式千、潘承毅《概率论与数理统计》（第五版） | [Higher Education Press](https://xuanshu.hep.com.cn/front/book/findBookDetails?bookId=5c9a64e9f18f967ee7f3805c) |
| Develop probability intuition | Blitzstein & Hwang, *Introduction to Probability* | [Harvard Stat 110](https://stat110.hsites.harvard.edu/) |
| Study applied probability | Bertsekas & Tsitsiklis, *Introduction to Probability* | [MIT 6.041](https://ocw.mit.edu/courses/6-041-probabilistic-systems-analysis-and-applied-probability-spring-2006/pages/syllabus/) |
| Connect probability and inference | DeGroot & Schervish, *Probability and Statistics* | [MIT 14.30 recommended reading](https://ocw.mit.edu/courses/14-30-introduction-to-statistical-method-in-economics-spring-2006/pages/readings/) |
| Survey statistical methods | Wasserman, *All of Statistics* | [CMU 36-705](https://stat.cmu.edu/~larry/%3Dstat705/syllabus.pdf#page=1) |
| Deepen inference skills | Casella & Berger, *Statistical Inference* | [CMU 36-700](https://www.stat.cmu.edu/~vventura/class/f19-700/syllabus.pdf#page=1) |

[See the reading list](probability-books.png)

- **Partial study** · A standalone book starts with its own topics. A branch can also have its own reading plan. A whole-direction plan enables full sync by default. Clear the checkbox if you only want credit for the selected books. The picker shows how many distinct topics those books cover.
- **Full completion** · Save 记录整方向已学, or finish every book and all covered topics with whole-direction sync enabled. Each of the seven branches then shows all six topics as learned. One new overview links the original 42 topics, preserving their IDs and prior records.
- **Corrections** · Inherited progress counts as reading evidence. It creates no test results. Reversing completion or deleting the direction record preserves independent records and self-tests. Routes, recommendations, assessments and enabled cross-subject links refresh. Outside prerequisites and personal additions keep their own progress.

## Start with distributed systems

Open 计算机科学与人工智能 → 未学习 → 按方向学习 and choose 查看方向 for 分布式系统. Search for `Distributed Systems` or `分布式系统` in your plan, the pending topics list, the topic catalog or the mind map. Use 加入学习计划 to pick books, or 设为下一步 on the planned shelf to set the recommendation goal as well.

![The four sections of Distributed Systems with sample progress and the reading list](distributed-systems.png)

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

Both tabs of 未学习 show up to six recommendations with the same independent ratings as the roadmap. Use 跳至下一步推荐 to skip a long list. Open a title for book details, or follow 先学 to visit a prerequisite on the map. Use 设为下一步 to set your goal. 查看完整推荐 opens the full comparison, normalized percentages, scoring explanation and chart export.

![Sample plan with next steps and book links](study-plan.png)

## Choose a textbook for your next topic

All **1,068 built-in topics** have reading recommendations. The [offline catalog](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.0/src/textbooks.txt) contains 359 textbooks, monographs and specialist readings with 1,626 topic links. Computing has 171 titles, mathematics 152 and physics 133. The counts overlap because one book may serve several subjects.

1. Open 知识点 (topics) or 路线图 → 下一步推荐 (next steps). Independent scores, normalized shares and personal goals show suggested reading. The recommendation explanation includes a book for the first missing prerequisite. SVG exports include the title and authors.
2. Open 教材库 from any shelf. Search by title, author, university, course code or topic. Try `MIT 6.006`, `CMU` or `CLRS`. 教材详情 lists the authors, difficulty, source, covered topics and related topics in other subjects.
3. Add the book to the planned, active or completed shelf. Enter the page count for your edition when you start reading. Use 选择知识点 to adjust its scope. Selecting the same catalog title again in one subject opens the existing record.
4. Confirm the topics in 正在学习 → 更新进度. Saving refreshes routes, recommendations, skill estimates and enabled cross-subject links. Problem solving and research skills require separate evidence.

For example, *Introduction to Algorithms* covers eight computing topics. In manual mode at 50% page progress, checking off graph algorithms and network flows alone gives reading credit to that one topic. Edition coverage can vary.

![Books and course references on a sample next-step board](textbooks.png)

**Sources**　The selection draws from 20 universities in the [QS 2027 global top 100](https://www.topuniversities.com/student-info/choosing-university/worlds-top-100-universities) and a Boston University Android course. The [source index](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.0/src/book-sources.txt) links 76 entries to course materials, including [MIT 6.006](https://ocw.mit.edu/courses/6-006-introduction-to-algorithms-fall-2011/pages/readings/), [CMU 15-213](https://www.cs.cmu.edu/~213/textbook.html), [MIT 18.06](https://ocw.mit.edu/courses/18-06-linear-algebra-spring-2010/pages/syllabus/) and [MIT 8.04](https://ocw.mit.edu/courses/8-04-quantum-physics-i-spring-2016/pages/syllabus/). These include past syllabi and optional readings. A listing does not imply current adoption or endorsement. Other references link to author or publisher pages or a WorldCat search. OrbitAtlas maps themes to topics. Research-level recommendations provide background for independent verification.

The app includes bibliographic metadata. It does not distribute textbook files. New preprints and custom topics receive background suggestions from prerequisites, related branches or a research methods book. Reading a background text does not complete a preprint. Opening a source is optional. WorldCat searches use only public book titles and authors.

## Start with Physics

Open 物理学 → 正在学习, add *Quantum Mechanics* and review the suggested topics. Keep only what you actually studied. Set 量子纠错与稳定子 as a goal to see which quantum channels and entanglement concepts you still need. Mathematics can then recommend relevant coding theory.

The [384 physics tasks](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.0/src/physics.txt) cover mechanics and continua, electromagnetism and optics, thermodynamics and statistical physics, quantum and atomic physics, condensed matter and materials, field theory and particle and nuclear physics, gravity and astrophysics, and experimental and computational physics. Each dimension contains eight branches and 48 topics. Open 来源与评分口径 → 查看物理学分支索引 to jump to a branch.

## Cross-subject progress

In a legacy record that shares overall book progress, suppose you have read 192 of 320 pages of a linear algebra book in Mathematics and linked it to six topics covering matrices, vector spaces, determinants, eigenvalues, inner products and spectral decomposition. Computing shows **60% progress** for Vector Spaces and Matrix Decomposition. All six topics must be complete to finish the combined topic. Physics uses four of the six topics for its own linear algebra requirement. Supervised learning still requires other prerequisites, including statistics.

![Six computing topics gained progress in this example, including 60% for Vector Spaces and Matrix Decomposition](cross-subject.png)

1. Link a book, course or project to the topics you actually studied. Saving changes updates related progress, routes, ratings and skill estimates. Existing topic links work after upgrading.
2. Open 跨学科同步 in the sidebar. Click a subject name to see all incoming links. Click a number to see which topics gained progress (进度提升), reached completion (同步完成) or contributed to an assessment (计入评估). Each count includes a receiving topic once, even when several groups contribute. Progress gains include completions.
3. Read each row from left to right. The arrow points from the source to the receiving topic. The bar shows the progress that group can transfer. Links marked 仅用于推荐 only inform recommendations. Click 展开 or a badge such as +5 to inspect all sources, reading records and the calculation. Here you can disable one built-in direction or remove a custom link.
4. Search matches both ends of every connection, including collapsed sources. Click a topic to open its mind map. Back restores the filters, page and expanded details. Select 重置 to clear the filters or 收起概览 to make more room for the list.
5. Open 添加关联 to connect two subjects, including your own. By default the left topic supports the right one. Only choose 同一知识 for comparable learning tasks. The picker excludes research feed entries.
6. Set 监督学习与泛化 as your computing goal. Mathematics can now suggest a foundation for that goal or an earlier prerequisite that you can start today. Open 目标依据 for source details. Assessments and exported skill charts count the topics whose scores actually use shared evidence.

There are **790 linked pairs**. [Computing and mathematics](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.0/src/bridges.txt) share 316 pairs. The [physics table](https://github.com/StarlitPupils/OrbitAtlas/blob/v1.4.0/src/physics-links.txt) covers 194 physics topics, with 342 links to mathematics and 132 to computing. The interface groups them by recipient and direction. Only original records from a direct source can contribute. A third subject cannot relay the same credit back.

| Relationship | How it affects learning |
| --- | --- |
| Equivalent | The higher progress wins. Completing either side completes the other. The receiving route still checks all its own prerequisites. |
| Combined coverage | The detailed topics contribute equally, with missing items worth zero. In reverse, a broad overview can give each detail up to 50% progress and cannot complete it. |
| Helpful foundation | Influences recommendations only. Studying mathematics alone earns no completion or skill points for machine learning. |

## Get started

1. Open OrbitAtlas from the Start menu, its desktop shortcut or an extracted portable folder.
2. Open a subject and add books, courses or projects to the completed, active or planned shelf. Review any title-based topic suggestions against the chapters you actually studied.
3. Open Roadmap for the horizontal learning route. Columns advance from prerequisites to applications. Fields at the same depth can progress in parallel. Hover over a group to inspect its links or click it to see its topics and related fields. Switch to all topics or enable all connections for the full detail.
4. Next-step recommendations show an independent rating for each of up to six directions. Switch to normalized shares or select a goal to compare baseline and goal-adjusted ratings within the same group.
5. In Mind Map, drill into areas, branches and topics. The map redistributes nodes across the available width and height when the window is resized or restored. The map toolbar has its own Back button for retracing searches and cross-branch visits. Fit to Window brings the whole current neighborhood into view.
6. Knowledge Points, the sixth subject module, includes planned, active and completed topics. Filter by area and study stage, sort difficulty in either direction or sort by prerequisite depth. The filtered list can be exported.
7. In Assessment → 知识点自测, select a topic, follow its task and record the result. You can review and correct previous attempts.

The 动效 switch at the top right controls subject scenes, starlight, gauges, radar ticks and route animation. OrbitAtlas remembers the setting on this computer. Turning off motion here or in Windows keeps the illustrations and completed paths visible. Subject animations pause when minimized, hidden in the tray or scrolled out of view. Enlarging a scene pauses the other cards and the background lights.

## Start with Mathematics

Select 数学 in the template library. Its eight dimensions cover foundations and logic, algebra and representation theory, number theory and arithmetic geometry, analysis and differential equations, geometry and topology, probability and statistics, discrete mathematics and optimization, and computational and applied mathematics. The branch index under 来源与评分口径 opens the corresponding mind map.

Try adding *Linear Algebra* to the active shelf. Review the suggested topics and keep only the chapters you studied. Open the algebra and representation theory axis to compare linear algebra, group theory and field theory. Set Galois correspondence as a goal to see which prerequisites you still need, including splitting fields and quotient groups.

## Horizontal routes and completion

In 路线图 → 完整路线, drag with the left or middle mouse button to pan in any direction. This also works on a zoomed mind map. A click still opens the node. The scrollbars and 向左 / 向右 buttons remain available.

The route view reuses nearby cards and draws connections in sections. Completed paths stay cyan while panning. Hover effects and laser pulses pause until movement stops. Smooth edges return at rest, and lasers resume if motion is enabled. Exports still contain all nodes and connections in the selected scope.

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

Open 路线图 → 下一步推荐 → 学科权重. Enter seven integer percentages totaling 100%. Save or restore defaults separately in each subject. These preferences leave ability scores, book progress and prerequisite gates intact. Open 计算依据 for the active pace and factor contributions.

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

**[GPT-6.3 Astra](https://deploymentsafety.openai.com/gpt-6-3-astra/agentic-safe-completions) is the reference for 100 points.** Scores are estimated locally. The app sends no questions to a model. For manual calibration, use identical questions, time limits, tools and grading rules. Only covered topics receive `min(1, learner score / GPT-6.3 Astra score)`. The reference score must be positive. GPT-6.2 Astra results from v1.1.0 and earlier remain visible in 查看旧版校准. You can reuse the topic selection and enter new scores. Until then, study records and self-tests determine the estimate.

Open 能力评估 → 查看计分明细 to filter topics by multiple books, prerequisite adjustments, tests or calibration. Each topic shows its inputs, changes in mastery, aggregation weight and test intervals. The same calculations feed the two radar charts and their SVG exports.

![Sample mathematics assessment with the overall score and self-test coverage](assessment.png)

[See how the app scores conditional probability and Bayes’ rule](assessment-detail.png). Both screenshots use sample records.

### Study evidence and complementary books

Each record contributes progress times an evidence factor times a completion factor. Reading, recall, exercises and project verification carry 0.28, 0.43, 0.62 and 0.78. Incomplete work receives a factor of 0.65 even when archived. Page estimates grant reading credit and manual selections take precedence. A plan, a course or inherited credit from a completed direction cannot count as an extra book.

Start with the strongest record `B`. Group catalog copies by original title and author and personal books by normalized title. An anonymous copy of a catalog title merges with the strongest matching book. Different authors of the same title remain distinct. Keep only the best positive contribution per book on this topic. For the contributions `bᵢ` of the remaining books after excluding the strongest book, the prior is `B + 0.18 × (1 − B) × [1 − ∏(1 − bᵢ)]`. Equally strong additional books give diminishing returns. Reading alone is bounded by 0.4096.

Cross-subject transfer uses 80% of the direct source estimate from local study and practice. Bundles use the mean. Reverse overviews receive another 50% discount. The higher of local and transferred evidence becomes the prior for local practice. Only the receiving curriculum applies its prerequisite adjustment. Test counts, review dates, calibrations and secondhand credits stay out of transfers.

### Practice and review

Group each topic’s tests by local date and use the latest five practice days. Multiply successes for recall, independent problems and transfer tasks by 0.55, 0.80 and 0.95 respectively and divide their sum by that day’s total attempts. Combine up to ten attempts per day with four units of weight for the prior. Tests leave page counts, shelves and route completion unchanged.

Below 70% accuracy on the latest test day, review the next day. At least five attempts and 85% accuracy on each of the last two practice days extend the interval to 21 days. Otherwise it is seven days.

### Required prerequisites and difficulty

Each gap equals one minus the greater of progress and mastery before prerequisite adjustments. Halve the impact for every additional edge beyond a direct prerequisite. Let `G` be the largest gap over all paths and `A` the mean direct gap. Multiply estimated mastery by `1 − 0.24 × (0.6G + 0.4A)`. A shared ancestor contributes through its strongest path only. Optional links incur no penalty. Filling or reopening a gap recomputes the estimate without rewriting completion. A manual benchmark still overrides the estimate on its scope.

For level `L` from 1 to 5, longest prerequisite depth `d` and direct prerequisites beyond the first `b`, the weight is `3^((L−1)/4) × (1 + 0.15d/(d+3) + 0.10b/(b+2))`. Each branch and dimension includes all its topics, with zero for missing evidence. Its score is `100 × weighted mean^1.6`. The overall score averages dimensions equally.

### Self-test accuracy and coverage

The app computes [Wilson intervals for accuracy](https://www.itl.nist.gov/div898/handbook/prc/section2/prc241.htm) separately for each practice mode. Above ten daily attempts, successes and trials in every mode are scaled by the same fraction. The 95% limits are approximate with these capped counts. Repeated questions, varying difficulty and self-grading can affect interpretation.

Coverage is the share of topic weight using local tests, excluding calibrated topics. The overview averages dimension coverage equally. Statistical estimates of accuracy are available only in individual topic details.

The design draws on meta-analyses of [retrieval practice](https://pubmed.ncbi.nlm.nih.gov/25150680/) and [distributed practice](https://pubmed.ncbi.nlm.nih.gov/16719566/). Users check their own results. Weights, review intervals and score compression are heuristics that have yet to be calibrated against learning outcomes.

### Exploring the charts

Subject, branch and subgroup charts have **at most eight axes**. One or two items use bars on the same scale. Above eight branches, the app first groups related topics, then splits larger sets into balanced groups in catalog order as many times as needed. This also applies to frontier readings, custom subjects and future branches. For custom groups, use names such as “Graphics / Modeling” and “Graphics / Rendering” to keep related branches together when grouping is needed.

Under **能力评估 → 维度明细** (Assessment → Dimension details), each third-level chart has a shortcut and a score under its parent dimension. The example uses sample records and one frontier reading. Software and Information Systems shows six axes for its 17 branches.

![Six-axis overview and direct shortcuts to the groups](assessment-groups.png)

Select [Android 开发](assessment-android.png) to jump to all eight Android branches. You can also open a group from an axis or a row. Use 返回上一级 or Alt + Left to go up one level. At the last level, click an axis for its mind map or a row to jump to the first unfinished topic.

Each group uses the weighted evidence of its topics. The dimension and overall scoring rules stay the same. Shared topics count only in their original branch. 导出分支图 exports the selected dimension’s overview, subcharts and branch details in a single SVG.

## Local storage and updates

For backward compatibility, books, notes, progress history, goals, self-tests and assessments remain under `%LOCALAPPDATA%\SCIpower`. Each subsequent save retains the previous XML version as a `.bak` file. Charts are exported to the `OrbitAtlas图表` folder in Windows Pictures. To move records to another computer, exit the app and copy the entire study-data directory.

Computing keeps its original `library.xml`. Mathematics and Physics create `mathematics.xml` and `physics.xml` on first save. Each subject stores its own weights. Custom subjects keep their `subject-*.xml` files. Existing custom subjects named 数学, 物理 or 物理学 carry the 自定义 suffix and retain their own records. Return to 模板库 to switch subjects.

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

With a graphical desktop, run `.\test.ps1 -Desktop -Unreal` to test all three scenes, local retrieval, page persistence, conflicts, tray actions, handoff and shutdown using a temporary profile. Use `.\build.ps1 -ClassicOnly` for workbench development without UE. Packaging requires a complete engine bundle, notices and a Setup file within the previous updater’s 64 MiB limit.

Outputs are written to `dist`. Packaging reads the executable's version, requires the corresponding bilingual release notes and produces a standalone installer, a portable ZIP and SHA-256 checksums for both.

The built-in curriculum uses a December 2026 baseline and supports local additions. [CC2020](https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf) · [CS2023](https://csed.acm.org/knowledge-areas/) · [AAAI research areas](https://aaai.org/conference/aaai/aaai-27/areas-and-topics/) · [Stanford CS336](https://cs336.stanford.edu/) · [Stanford CS329Z](https://cs329z.stanford.edu/)
