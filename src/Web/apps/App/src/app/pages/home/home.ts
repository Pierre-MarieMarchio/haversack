import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '@haversack/ui';
import { Frame } from '../../shared/frame/frame';

@Component({
  imports: [Button, Frame, RouterLink],
  selector: 'app-home',
  styleUrl: './home.css',
  templateUrl: './home.html',
})
export class Home {}
