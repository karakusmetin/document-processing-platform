import { Component } from '@angular/core';
import { ConverterWorkspace } from './components/converter-workspace/converter-workspace';
import { SiteHeader } from './components/site-header/site-header';
import { ToolList } from './components/tool-list/tool-list';

@Component({
  imports: [ConverterWorkspace, SiteHeader, ToolList],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {}
