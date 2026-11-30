import { Component, OnInit, OnDestroy, ViewEncapsulation } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SiteNavBarComponent } from '../../nav/site-nav-bar.component';
import { CategoriesMenuComponent } from '../../shop/categories-menu/categories-menu.component';
import { ShopLayoutComponent } from '../shop-layout/shop-layout.component';

@Component({
  selector: 'app-shop-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, SiteNavBarComponent, CategoriesMenuComponent],
  templateUrl: '../shop-layout/shop-layout.component.html',
  styleUrl:    '../shop-layout/shop-layout.component.css',
  encapsulation: ViewEncapsulation.None
})
export class NoShopLayoutComponent extends ShopLayoutComponent implements OnInit, OnDestroy
{
  override updateBackgroundAndTransparent(url: string)
  {
    super.updateBackgroundAndTransparent(url);
    this.bgTransparentClass = 'shopLayoutTransparent';
    this.backCss            = 'soccerBaseBg soccerBg1 soccerBgTran';
  }
}
