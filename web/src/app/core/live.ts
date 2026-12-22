import { Injectable, OnDestroy } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';

@Injectable()
export class Live implements OnDestroy {
  private connection: HubConnection | null = null;

  async watch(menuId: string, onChange: () => void): Promise<boolean> {
    try {
      const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr');
      const connection = new HubConnectionBuilder().withUrl('hubs/menus').withAutomaticReconnect().configureLogging(LogLevel.None).build();
      connection.on('progress', () => onChange());
      connection.onreconnected(() => connection.invoke('Watch', menuId));
      await connection.start();
      await connection.invoke('Watch', menuId);
      this.connection = connection;
      return true;
    } catch {
      return false;
    }
  }

  ngOnDestroy(): void {
    void this.connection?.stop();
  }
}
